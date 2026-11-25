-- Religious Congregations: the two Acutis menu features move from ids 10 / 11 to 12 / 13 (owner decision 2026-11-24, option A).
--   12 Congregations          /congregations          the global congregation master (ParishAcutisFeature.Congregations)
--   13 Congregation Requests  /congregation-requests  the review of the dioceses' requests (ParishAcutisFeature.CongregationRequests)
-- Why: script 463 seeded them as 10 / 11; on 2026-11-24 another team's CFR Sync script took ids 10 / 11 on the shared development database
-- ("CFR Sync - Diocese" /cfr-sync-diocese, "CFR Sync - Parish" /cfr-sync-parish), so the Acutis menu lost both entries and the pages, which find their
-- right by route, became read only. This script leaves ids 10 / 11 as they are (they belong to CFR Sync now) and does not edit script 463 (already applied).
-- Placement as in 463: top items (Kind 1) in the Administration section with Parish's SortOrder, so they sort after it by Id.
-- Right: Read/Write for role 1 Acutis Admin only (ParishAcutis.Role, script 051).
-- Guard: if id 12 or 13 already holds a different menu (another route), the script stops with an error and changes nothing, so it never overwrites
-- someone else's feature. Safe to run more than once. Run with sqlcmd -C -I -b, after 463.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (12, N'Congregations',         N'/congregations',         N'Building'),
    (13, N'Congregation Requests', N'/congregation-requests', N'ClipboardCheck');

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> f.RoutePath)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 12 or 13 already holds another menu; nothing was changed. Choose free ids and update ParishAcutisFeature.', 16, 1);
    RETURN;
END;

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 4), 4);

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> 1 OR ISNULL(target.Icon, N'') <> source.Icon
                  OR target.SortOrder <> @SortOrder) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = 1, Icon = source.Icon, SortOrder = @SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, 1, source.RoutePath, source.Icon, @SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO

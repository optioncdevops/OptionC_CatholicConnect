-- Seminary Portal, Acutis side: the menu "Seminaries" of the Parish Acutis portal (owner decision 2026-12-01: add and oversee seminaries like Acutis > Congregations).
--   18 Seminaries  /seminaries  every seminary with its owner: Add Seminary, Edit, Activate / Deactivate, Transfer Ownership (ParishAcutisFeature.Seminaries; procedure
--                               Seminary.usp_AcutisSeminary_Manage, script 636)
-- Placement as in 482: a top item (Kind 1) in the Administration section with Parish's SortOrder, so it sorts after Congregations and Organizations by Id.
-- Right: Read/Write for role 1 Acutis Admin only (ParishAcutis.Role, script 051).
-- Guard: if id 18 already holds a different menu (another route), the script stops with an error and changes nothing, so it never overwrites someone else's feature.
-- Safe to run more than once. Run with sqlcmd -C -I -b, after 482 and 636.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (18, N'Seminaries', N'/seminaries', N'GraduationCap');

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> f.RoutePath)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 18 already holds another menu; nothing was changed. Choose a free id and update ParishAcutisFeature.', 16, 1);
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

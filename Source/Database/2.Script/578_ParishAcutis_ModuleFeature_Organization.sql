-- The Organization features move from Donor (SuperAdmin) to the Acutis portal (CHMS), owner decisions 2026-11-26: the Acutis menu feature of the list.
--   14 Organizations  /organizations  the Donor and Event organisations, data in optionccom_ed (ParishAcutisFeature.Organizations)
-- Id 14 was free on the development database and on every branch on 2026-11-26 (12 and 13 are the congregations, script 482). Feature 15 Organization Access
-- Rights is seeded by the script of the step that builds its page, so the menu never links to a page that does not exist. (The first version of this script, applied
-- once on 2026-11-26 before any other use, also seeded 15; that row was removed from the development database the same day.)
-- Placement as in 482: top items (Kind 1) with Parish's SortOrder, so they sort after the Administration items by Id. Icons from the app's menu map (navIcons.ts).
-- Right: Read/Write for role 1 Acutis Admin only (ParishAcutis.Role, script 051); other roles get it through User Rights.
-- Guard: if id 14 already holds a different menu (another route), the script stops with an error and changes nothing.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (14, N'Organizations', N'/organizations', N'Handshake');

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> f.RoutePath)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 14 already holds another menu; nothing was changed. Choose a free id and update ParishAcutisFeature.', 16, 1);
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

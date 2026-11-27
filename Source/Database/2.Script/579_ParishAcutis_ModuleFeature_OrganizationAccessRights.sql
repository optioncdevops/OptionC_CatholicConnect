-- ParishAcutis phase 11 step 3 (the Organization features move from the Donor SuperAdmin to the Acutis portal, owner decisions 2026-11-26): the Acutis menu feature of
-- the access-rights page, seeded with the page itself (script 578 seeded only 14).
--   15 Organization Rights  /organization-access-rights  (title changed from "Organization Access Rights" on 2026-11-26 at the owner's request, before any other use)  the Donor and Event access of each organisation (ParishAcutisFeature.OrganizationAccessRights)
-- Id 15 was free on the development database and on every branch on 2026-11-26. Placement, right and guard as in 578: a top item (Kind 1) with Parish's SortOrder,
-- Read/Write for role 1 Acutis Admin only (other roles through User Rights); if id 15 already holds a different menu (another route) the script stops and changes
-- nothing. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (15, N'Organization Rights', N'/organization-access-rights', N'ListChecks');

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> f.RoutePath)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 15 already holds another menu; nothing was changed. Choose a free id and update ParishAcutisFeature.', 16, 1);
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

-- AIAssistant script 030: the "AI Security" page of the Acutis menu (ParishAcutis.ModuleFeature id 29) and its default right.
--   29 AI Security   /ai-security   the report of the chat messages the assistant refused as not allowed (who, which diocese or parish, when, the category, the message excerpt), for staff to review
-- It is a Kind 2 page under the group 19 "AI Integration" (script 025), the last in the group (SortOrder 9). Icon ShieldCheck (the menu icon map of the Acutis app, navIcons.ts, has no ShieldAlert).
-- Right: Read/Write for role 1 Acutis Admin only; every other role gets a right on the User Rights page. The page needs Read to list and Read/Write to mark an event reviewed
-- (AIAssistantFeature.Security = 29).
-- Guard: if id 29 already holds a different menu (another route), the script stops with an error, shows the row and changes nothing. A row that already has the route /ai-security gets the title,
-- icon, parent, kind and sort order of this script. The group 19 must exist (script 025 is applied first): without it the script stops with an error and changes nothing.
-- Id 29 is free on the shared development database (ids 19 to 22 and 24 to 28 are the AI Integration menu; 23 is Institutions).
-- Depends on: 025 (the group 19) and the Acutis menu of 2.Script.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature WHERE Id = 19)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 19 (the AI Integration group) does not exist; apply script 025 first. Nothing was changed.', 16, 1);
    RETURN;
END;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NOT NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (29, 19, N'AI Security', 2, N'/ai-security', N'ShieldCheck', 9);

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N''))
BEGIN
    ROLLBACK TRANSACTION;
    SELECT mf.Id, mf.ParentId, mf.Title AS FoundTitle, mf.RoutePath AS FoundRoute, f.Title AS ExpectedTitle, f.RoutePath AS ExpectedRoute
    FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
    WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'');
    RAISERROR (N'ParishAcutis.ModuleFeature id 29 already holds another menu; nothing was changed. Choose a free id and update AIAssistantFeature.', 16, 1);
    RETURN;
END;

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.Title <> source.Title OR ISNULL(target.ParentId, 0) <> ISNULL(source.ParentId, 0) OR target.Kind <> source.Kind OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET Title = source.Title, ParentId = source.ParentId, Kind = source.Kind, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO

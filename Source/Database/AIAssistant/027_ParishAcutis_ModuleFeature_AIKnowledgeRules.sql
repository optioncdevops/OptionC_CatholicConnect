-- Two more pages under the "AI Integration" group of the Acutis menu (script 013): the staff screens of the knowledge catalog and of the guardrail rules.
--   24 AI Knowledge   /ai-knowledge   review, edit and publish what the assistant knows about each portal (versions, pages, the diff against the Published version, the glossary)
--   25 AI Rules       /ai-rules       the guardrail rules: the locked baseline (read only) and the staff rules (add, edit, switch on or off, history, the rules pack the model reads)
-- Ids 24 and 25 are free in every script of Source/Database (the highest ParishAcutis.ModuleFeature id in use is 23, script 013).
-- Children are Kind 2 under group 19 (script 013); sort order 5 and 6 follow the four pages of script 013.
-- Right: Read/Write for role 1 Acutis Admin only, the same as script 013; every other role gets a right on the User Rights page.
-- Icons are names that exist in the shared menu map of the frontend (navIcons.ts): BookOpenText for the knowledge, Gavel for the rules.
-- Guard: if one of these ids already holds a different menu (another route), the script stops with an error and changes nothing.
-- Depends on 013. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NOT NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (24, 19, N'AI Knowledge', 2, N'/ai-knowledge', N'BookOpenText', 5),
    (25, 19, N'AI Rules',     2, N'/ai-rules',     N'Gavel',        6);

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'') OR mf.Title <> f.Title)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature ids 24 and 25 already hold another menu; nothing was changed. Choose free ids and update AIAssistantFeature.', 16, 1);
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature WHERE Id = 19)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'The AI Integration group (ParishAcutis.ModuleFeature id 19, script 013) does not exist; run script 013 first. Nothing was changed.', 16, 1);
    RETURN;
END;

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, 0) <> ISNULL(source.ParentId, 0) OR target.Kind <> source.Kind OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET ParentId = source.ParentId, Kind = source.Kind, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE f.RoutePath IS NOT NULL
  AND EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO

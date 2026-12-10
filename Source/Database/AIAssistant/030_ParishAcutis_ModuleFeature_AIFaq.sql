-- One more page under the "AI Integration" group of the Acutis menu (script 013): the staff screens of the FAQ answer store (token savings, stage 2).
--   26 AI FAQ   /ai-faq   the FAQ entries the chat answers from with no model tokens (list, add, edit, activate, retire) and, from the same menu page, the Top Questions screen (/ai-questions: what
--                         people ask most, make a FAQ entry from a question, dismiss one). Both screens belong to the one menu row: the page right of /ai-faq covers /ai-questions.
-- Id 26 is free in every script of Source/Database (the highest ParishAcutis.ModuleFeature id in use is 25, script 027); it is AIAssistantFeature.Faq in the API.
-- Child is Kind 2 under group 19 (script 013); sort order 7 follows the six pages of scripts 013 and 027.
-- Right: Read/Write for role 1 Acutis Admin only, the same as scripts 013 and 027; every other role gets a right on the User Rights page.
-- Icon is a name that exists in the shared menu map of the frontend (navIcons.ts): BookMarked, the saved answers.
-- Guard: if id 26 already holds a different menu (another route), the script stops with an error and changes nothing.
-- Depends on 013. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NOT NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (26, 19, N'AI FAQ', 2, N'/ai-faq', N'BookMarked', 7);

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'') OR mf.Title <> f.Title)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 26 already holds another menu; nothing was changed. Choose a free id and update AIAssistantFeature.', 16, 1);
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

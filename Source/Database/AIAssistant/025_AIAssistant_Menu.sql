-- AIAssistant script 025: the "AI Integration" menu of the Acutis portal (ParishAcutis.ModuleFeature ids 19 to 22 and 24 to 28) and its default rights.
--   19 AI Integration            group (no route, always shown when a child is allowed)
--   20 AI Customers   /ai-customers   the dioceses and parishes with the module: add and edit, users allowed, keys, models, test message
--   21 AI Usage       /ai-usage       the usage and token history per customer
--   22 AI Keys        /ai-keys        the platform keys and every client-key action; a separate right so key entry can be given to fewer people
--   24 AI Knowledge   /ai-knowledge   the knowledge catalog review and publish
--   25 AI Rules       /ai-rules       the guardrail rules
--   26 AI FAQ         /ai-faq         the FAQ answers (the Top Questions page /ai-questions belongs to the same menu page)
--   27 AI Settings    /ai-settings    the settings of the assistant
--   28 AI Providers & Models  /ai-providers   providers, models and token weights. It was first built on id 23, which the Institutions page (2.Script 836, ParishAcutisFeature.Institutions) also uses and which a pilot database
--                     already holds; this script moves it to 28: where id 23 still holds the AI page (route /ai-providers) its rights go to 28 and the old row is removed; id 23 is never touched when it holds another menu.
-- Children are Kind 2 under group 19. Right: Read/Write for role 1 Acutis Admin only; every other role gets a right on the User Rights page. Icons come from the app menu map (navIcons.ts).
-- Guard: if one of these ids already holds a different menu (another route; for the group 19 another title), the script stops with an error, lists the rows that hold the ids and changes nothing.
-- A row that already has the route of the AI menu is the AI menu from an earlier build of the shared database: its title, icon, parent, kind and sort order are set to the values below.
-- Depends on: the Acutis menu of 2.Script (ids 1 to 18 are taken; 18 is Seminaries).
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NOT NULL, SortOrder int NOT NULL);
DECLARE @TopSortOrder int = ISNULL((SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 4), 4);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (19, NULL, N'AI Integration',        1, NULL,               N'Activity',      @TopSortOrder),
    (20, 19,   N'AI Customers',          2, N'/ai-customers',   N'Building',      1),
    (21, 19,   N'AI Usage',              2, N'/ai-usage',       N'ClipboardList', 2),
    (22, 19,   N'AI Keys',               2, N'/ai-keys',        N'ShieldCheck',   3),
    (24, 19,   N'AI Knowledge',          2, N'/ai-knowledge',   N'BookOpenText',  5),
    (25, 19,   N'AI Rules',              2, N'/ai-rules',       N'Gavel',         6),
    (26, 19,   N'AI FAQ',                2, N'/ai-faq',         N'BookMarked',    7),
    (27, 19,   N'AI Settings',           2, N'/ai-settings',    N'Settings',      8),
    (28, 19,   N'AI Providers & Models', 2, N'/ai-providers',   N'Database',      4);

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'') OR (f.RoutePath IS NULL AND mf.Title <> f.Title))
BEGIN
    ROLLBACK TRANSACTION;
    SELECT mf.Id, mf.ParentId, mf.Title AS FoundTitle, mf.RoutePath AS FoundRoute, f.Title AS ExpectedTitle, f.RoutePath AS ExpectedRoute
    FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
    WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'') OR (f.RoutePath IS NULL AND mf.Title <> f.Title)
    ORDER BY mf.Id;
    RAISERROR (N'ParishAcutis.ModuleFeature ids 19 to 22 and 24 to 28 already hold another menu; nothing was changed. Choose free ids and update AIAssistantFeature.', 16, 1);
    RETURN;
END;

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.Title <> source.Title OR ISNULL(target.ParentId, 0) <> ISNULL(source.ParentId, 0) OR target.Kind <> source.Kind OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET Title = source.Title, ParentId = source.ParentId, Kind = source.Kind, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

-- the AI Providers & Models page of an earlier build sits on id 23 (Institutions' id): its rights go to 28 and the old row is removed; a row 23 with another route is left alone
IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature WHERE Id = 23 AND RoutePath = N'/ai-providers')
BEGIN
    INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
    SELECT mr.RoleId, 28, mr.AccessRight
    FROM ParishAcutis.ModuleRight AS mr
    WHERE mr.FeatureId = 23
      AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS x WHERE x.RoleId = mr.RoleId AND x.FeatureId = 28);
    DELETE FROM ParishAcutis.ModuleRight WHERE FeatureId = 23;
    DELETE FROM ParishAcutis.ModuleFeature WHERE Id = 23 AND RoutePath = N'/ai-providers';
END;

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE f.RoutePath IS NOT NULL
  AND EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO

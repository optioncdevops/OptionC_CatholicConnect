-- The "AI Integration" menu of the Acutis portal (owner decisions 2026-12-07: everything about the AI assistant is managed in ParishAcutis only).
--   19 AI Integration            group (no route, always shown when a child is allowed)
--   20 AI Customers   /ai-customers   the dioceses and parishes with the module: Add/Edit, users allowed, limits, tokens, test message
--   21 AI Usage       /ai-usage       the usage and token history per customer
--   22 AI Keys        /ai-keys        the platform keys and every client-key action (add, test, disable); a separate right so key entry can be given to fewer people
--   23 AI Providers & Models  /ai-providers   providers, models, prices and token weights
-- Ids 19 to 23 were free on every remote branch on 2026-12-07 (the highest in use is 18, Seminaries, script 637; the first draft used 18 to 22 and collided with it before any shared apply).
-- Children are Kind 2 under group 19; the group has no route, so the sign-in menu shows it with every child the role may open (script 572).
-- Right: Read/Write for role 1 Acutis Admin only (ParishAcutis.Role, script 051); every other role gets a right on the User Rights page.
-- Icons come from the app's menu map (navIcons.ts); an unknown name shows a neutral dot, so these existing names are used until a Sparkles icon is added there.
-- Guard: if one of these ids already holds a different menu (another route), the script stops with an error and changes nothing.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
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
    (23, 19,   N'AI Providers & Models', 2, N'/ai-providers',   N'Database',      4);

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'') OR mf.Title <> f.Title)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature ids 19 to 23 already hold another menu; nothing was changed. Choose free ids and update ParishAcutisFeature.', 16, 1);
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

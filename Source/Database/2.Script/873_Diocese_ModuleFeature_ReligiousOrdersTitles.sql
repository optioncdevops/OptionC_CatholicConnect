-- Diocese menu titles (owner request 2026-12-11: "rename it in the Diocese menu and reports too", after script 872 renamed the Parish menu items): the two Members menu
-- items are renamed; ids, routes, parents, icons, sort order and rights do not change, so the pages, the sidebar position and every role's right stay as they are.
--
--   15 Religious Men     -> Religious Orders Men     (/religious-men, under 13 Members)
--   16 Religious Women   -> Religious Orders Women   (/religious-women, under 13 Members)
--
-- The Religious Men / Women Congregations items (71, 72) keep their titles. The report type names are renamed by 874 (Diocese) and 875 (Parish).
-- Order rule: do not run 008 or 142 after this script without running this script again (their MERGE sets the old titles).
-- Depends on: 008_Diocese_ModuleFeature.sql, 142_Diocese_ModuleFeature_SchoolMenu.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Rename TABLE (Id int NOT NULL PRIMARY KEY, RoutePath nvarchar(200) NOT NULL, OldTitle nvarchar(100) NOT NULL, NewTitle nvarchar(100) NOT NULL);
INSERT INTO @Rename (Id, RoutePath, OldTitle, NewTitle) VALUES
    (15, N'/religious-men',   N'Religious Men',   N'Religious Orders Men'),
    (16, N'/religious-women', N'Religious Women', N'Religious Orders Women');

-- Every row must be the one this script means (same route, the old or the new title); otherwise nothing changes.
IF EXISTS (SELECT 1 FROM @Rename AS r
           WHERE NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature AS f WHERE f.Id = r.Id AND f.RoutePath = r.RoutePath AND f.Title IN (r.OldTitle, r.NewTitle)))
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50000, 'Diocese.ModuleFeature rows 15 and 16 are not the Religious Men and Religious Women menu items; nothing was changed.', 1;
END;

UPDATE f SET Title = r.NewTitle
FROM Diocese.ModuleFeature AS f INNER JOIN @Rename AS r ON r.Id = f.Id
WHERE f.Title <> r.NewTitle;

COMMIT TRANSACTION;

SELECT f.Id, f.Title, f.RoutePath FROM Diocese.ModuleFeature AS f WHERE f.Id IN (15, 16) ORDER BY f.Id;

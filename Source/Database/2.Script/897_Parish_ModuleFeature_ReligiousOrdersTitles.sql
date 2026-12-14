-- Parish menu titles (owner request 2026-12-11: "Change the menu name of Religious Men to Religious Orders Men, same for women"): the two People menu items
-- are renamed; ids, routes, parents, icons, sort order and rights do not change, so the pages, the sidebar position and every role's right stay as they are.
--
--   36 Religious Men     -> Religious Orders Men     (/religious-men, under 4 People)
--   37 Religious Women   -> Religious Orders Women   (/religious-women, under 4 People)
--
-- Only the Parish portal menu (Parish.ModuleFeature). The Diocese portal menu, the custom report types and the directory report choices keep their own wording.
-- Order rule: do not run 054 or 148 after this script without running this script again (their MERGE sets the old titles).
-- Depends on: 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Rename TABLE (Id int NOT NULL PRIMARY KEY, RoutePath nvarchar(200) NOT NULL, OldTitle nvarchar(100) NOT NULL, NewTitle nvarchar(100) NOT NULL);
INSERT INTO @Rename (Id, RoutePath, OldTitle, NewTitle) VALUES
    (36, N'/religious-men',   N'Religious Men',   N'Religious Orders Men'),
    (37, N'/religious-women', N'Religious Women', N'Religious Orders Women');

-- Every row must be the one this script means (same route, the old or the new title); otherwise nothing changes.
IF EXISTS (SELECT 1 FROM @Rename AS r
           WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = r.Id AND f.RoutePath = r.RoutePath AND f.Title IN (r.OldTitle, r.NewTitle)))
BEGIN
    ROLLBACK TRANSACTION;
    THROW 50000, 'Parish.ModuleFeature rows 36 and 37 are not the Religious Men and Religious Women menu items; nothing was changed.', 1;
END;

UPDATE f SET Title = r.NewTitle
FROM Parish.ModuleFeature AS f INNER JOIN @Rename AS r ON r.Id = f.Id
WHERE f.Title <> r.NewTitle;

COMMIT TRANSACTION;

SELECT f.Id, f.Title, f.RoutePath FROM Parish.ModuleFeature AS f WHERE f.Id IN (36, 37) ORDER BY f.Id;

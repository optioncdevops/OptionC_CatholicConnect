-- Parish menu: three renames and one swap (owner request 2026-12-22).
--
--    39 Ministries               -> Groups And Associations  (the folder; its pages Council, Associations, Communities, My Ministries, Programs, Activities stay)
--   113 Religious Congregations  -> Religious Orders         (route /religious-congregations unchanged)
--   311 Community Directory      -> Parish Directory         (route /community-directory unchanged)
--   Institutions (100) and Religious Orders (113) swap places: Religious Orders now comes right after Institute, Institutions after it.
--
-- The sidebar (`buildNav`, src/app/components/layout/navTree.ts) orders every Parish.ModuleFeature row by SortOrder, then Id. Institute (38), Institutions (100),
-- Religious Orders (113), My Family (300) and Parish Directory (311) share SortOrder 11, so 113 (a higher id than 100) cannot come first by itself: 113 keeps 11
-- beside 38, and the rows that follow it move down one step, in the same order among themselves as before (script 891 set them):
--
--   100 Institutions             SortOrder 11 -> 12
--   300 My Family                SortOrder 11 -> 12
--   311 Parish Directory         SortOrder 11 -> 12
--     3 New Registrations        SortOrder 12 -> 13
--   305 Certificate Approvals    SortOrder 12 -> 13
--     4 People                   SortOrder 13 -> 14   (the next top-level row is 8 Sacramental Register, 20; the children of People keep their own order)
--
-- Ids, routes, icons and rights do not change. The page titles in the Parish app follow the new names in the same change.
-- Order rule: run after 891; do not run 054, 148, 335, 848, 853, 860, 889 or 891 after this script without running this script again.
-- Depends on: 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql, 335 (113), 848 (300), 853 (305), 860 (311), 891.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Menu TABLE (Id int NOT NULL PRIMARY KEY, OldTitle nvarchar(100) NOT NULL, NewTitle nvarchar(100) NOT NULL, RoutePath nvarchar(200) NULL, SortOrder int NOT NULL);
INSERT INTO @Menu (Id, OldTitle, NewTitle, RoutePath, SortOrder) VALUES
    (39,  N'Ministries',              N'Groups And Associations', NULL,                        27),
    (113, N'Religious Congregations', N'Religious Orders',        N'/religious-congregations', 11),
    (100, N'Institutions',            N'Institutions',            N'/institutions',            12),
    (300, N'My Family',               N'My Family',               NULL,                        12),
    (311, N'Community Directory',     N'Parish Directory',        N'/community-directory',     12),
    (3,   N'New Registrations',       N'New Registrations',       N'/registrations',           13),
    (305, N'Certificate Approvals',   N'Certificate Approvals',   N'/certificate-approvals',   13),
    (4,   N'People',                  N'People',                  NULL,                        14);

-- Every row must be the one this script means (the old or the new title, the same route, a top-level item); otherwise nothing changes.
IF EXISTS (SELECT 1 FROM @Menu AS m
           WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f
                             WHERE f.Id = m.Id AND f.Title IN (m.OldTitle, m.NewTitle) AND ISNULL(f.RoutePath, N'') = ISNULL(m.RoutePath, N'')
                                   AND f.Kind = 1 AND f.ParentId IS NULL))
    THROW 50004, 'A Parish.ModuleFeature row of the menu change (3, 4, 39, 100, 113, 300, 305, 311) is missing, moved or belongs to another page: run 054, 148, 335, 848, 853, 860 and 891 first.', 1;

UPDATE f
SET f.Title = m.NewTitle, f.SortOrder = m.SortOrder
FROM Parish.ModuleFeature AS f
     INNER JOIN @Menu AS m ON m.Id = f.Id
WHERE f.Title <> m.NewTitle OR f.SortOrder <> m.SortOrder;

COMMIT TRANSACTION;
GO

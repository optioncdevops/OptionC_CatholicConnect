-- Parish menu order (owner request 2026-12-10): New Registrations and Certificate Approvals move under the Parish section, Family Transfers becomes a tab of
-- the Families page, Households comes before Families in the People folder, and Family Formations sits next to People.
--
-- The sidebar (`buildNav`, src/app/components/layout/navTree.ts) orders every Parish.ModuleFeature row by SortOrder, then Id; a section header (Kind 0) starts
-- a section; a Kind 2 row is drawn only under a Kind 1 row without a route. The rows change as follows (ids, titles, routes and rights unchanged):
--
--   111 Parish 360 View        SortOrder 3 -> 2   (stays in the unlabelled top block after Dashboard and Cluster Dashboard)
--    30 Parish (header)        SortOrder 4 -> 3   (the section now starts before New Registrations)
--     3 New Registrations      SortOrder 2 -> 4   (first item of the Parish section)
--   305 Certificate Approvals  SortOrder 3 -> 4   (second item of the Parish section, after New Registrations by Id, before 31 Diocese)
--   303 Households             SortOrder 14 -> 13 (before 5 Families in the People folder; the folder 4 People is 13 too and comes first by Id)
--   307 Family Transfers       ParentId NULL -> 5, Kind 1 -> 2, Icon RefreshCw -> NULL, SortOrder 4 -> 14: a rights row of the Families page, like the
--                              Parish Store tab rows 119 to 126 under 117. It is no longer drawn in the sidebar (its parent 5 is a page, not a folder), it stays
--                              in the session menu with its route, so the Families page shows the Family Transfers tab to a role with Read Only or
--                              Read/Write on it, and the User Rights pages list it as Families > Family Transfers (SortOrder 14, right after Families by Id).
--   308 Family Formations      SortOrder 4 -> 19  (the item right after the People folder, before 8 Sacramental Register 20)
--
-- The API checks feature 307 by id (`ParishFeature.FamilyTransfers`) as before; no Parish.ModuleRight row changes. The route /family-transfers stays and opens the
-- Families page on its Family Transfers tab (the saved notifications link to it).
-- Order rule: do not run 054, 148, 853, 855 or 857 after this script without running this script again (054 and 148 MERGE rows 3, 5, 30 and 111; the others
-- only insert a missing row, so they matter only on a database without the rows).
-- Depends on: 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql, 852_Parish_Household.sql / 854 (303), 853 (305), 855 (307), 857 (308).
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Order TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(200) NULL, ParentId int NULL, Kind tinyint NOT NULL,
                      Icon nvarchar(50) NULL, SortOrder int NOT NULL);
INSERT INTO @Order (Id, Title, RoutePath, ParentId, Kind, Icon, SortOrder) VALUES
    (111, N'Parish 360 View',       N'/parish-360',            NULL, 1, N'Globe',          2),
    (30,  N'Parish',                NULL,                      NULL, 0, NULL,              3),
    (3,   N'New Registrations',     N'/registrations',         NULL, 1, N'UserPlus',       4),
    (305, N'Certificate Approvals', N'/certificate-approvals', NULL, 1, N'ClipboardCheck', 4),
    (303, N'Households',            N'/households',            4,    2, NULL,              13),
    (307, N'Family Transfers',      N'/family-transfers',      5,    2, NULL,              14),
    (308, N'Family Formations',     N'/family-formations',     NULL, 1, N'UserPlus',       19);

-- Every row must be the one this script means (same title and route); otherwise nothing changes.
IF EXISTS (SELECT 1 FROM @Order AS o WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = o.Id AND f.Title = o.Title AND ISNULL(f.RoutePath, N'') = ISNULL(o.RoutePath, N'')))
    THROW 50004, 'A Parish.ModuleFeature row of the menu order (3, 30, 111, 303, 305, 307, 308) is missing or belongs to another page: run 054, 148, 852, 853, 855 and 857 first.', 1;

-- The parent of the Family Transfers rights row must be the Families page.
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 5 AND RoutePath = N'/families' AND Kind = 2)
    THROW 50004, 'Parish.ModuleFeature 5 is not the Families page: the Family Transfers tab row cannot be placed under it.', 1;

UPDATE f
SET f.ParentId = o.ParentId, f.Kind = o.Kind, f.Icon = o.Icon, f.SortOrder = o.SortOrder
FROM Parish.ModuleFeature AS f
     INNER JOIN @Order AS o ON o.Id = f.Id
WHERE ISNULL(f.ParentId, -1) <> ISNULL(o.ParentId, -1) OR f.Kind <> o.Kind OR ISNULL(f.Icon, N'') <> ISNULL(o.Icon, N'') OR f.SortOrder <> o.SortOrder;

COMMIT TRANSACTION;
GO

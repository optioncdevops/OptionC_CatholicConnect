-- Parish menu order, second step (owner request 2026-12-11): New Registrations and Certificate Approvals move from the top of the Parish section to the place
-- right after Community Directory, before the People folder. Follows 889, which put them at the top of the section.
--
-- The sidebar (`buildNav`, src/app/components/layout/navTree.ts) orders every Parish.ModuleFeature row by SortOrder, then Id. Community Directory (311) shares
-- SortOrder 12 with Institutions, Religious Congregations and My Family, and the two moved rows have lower ids (3, 305 < 311), so they cannot simply take 12:
-- the four rows of 12 move down to 11 (after 38 Institute by Id, same order among themselves as before), and the two moved rows take the freed 12, before
-- 4 People (13). Ids, titles, routes, icons and rights do not change; the children of My Family keep their own order inside the folder.
--
--   100 Institutions             SortOrder 12 -> 11
--   113 Religious Congregations  SortOrder 12 -> 11
--   300 My Family                SortOrder 12 -> 11
--   311 Community Directory      SortOrder 12 -> 11
--     3 New Registrations        SortOrder  4 -> 12  (right after Community Directory)
--   305 Certificate Approvals    SortOrder  4 -> 12  (after New Registrations by Id, before 4 People 13)
--
-- Row 311 (Community Directory, Parish.usp_CommunityDirectory_Get) was added to the development database on 2026-12-10 by work that is not on this branch;
-- no script here creates it. On a database without row 311 this script still moves the other five rows (New Registrations and Certificate Approvals then
-- follow My Family); when the script that adds row 311 runs later, run this script again so that 311 takes SortOrder 11 and comes before the moved rows.
-- Order rule: run after 889; do not run 054, 148, 335, 848, 853, 889 or the script that adds row 311 after this script without running this script again
-- (they set rows 3, 100, 113, 300, 305 or 311 to their own SortOrder).
-- Depends on: 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql, 335 (113), 848 (300), 853 (305), 889.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Order TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(200) NULL, SortOrder int NOT NULL);
INSERT INTO @Order (Id, Title, RoutePath, SortOrder) VALUES
    (100, N'Institutions',            N'/institutions',            11),
    (113, N'Religious Congregations', N'/religious-congregations', 11),
    (300, N'My Family',               NULL,                        11),
    (311, N'Community Directory',     N'/community-directory',     11),
    (3,   N'New Registrations',       N'/registrations',           12),
    (305, N'Certificate Approvals',   N'/certificate-approvals',   12);

-- Every row must be the one this script means (same title and route, a top-level item); otherwise nothing changes. Row 311 may be absent (see above), but
-- if it exists it must be Community Directory.
IF EXISTS (SELECT 1 FROM @Order AS o WHERE (o.Id <> 311 OR EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 311))
                                       AND NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f
                                                       WHERE f.Id = o.Id AND f.Title = o.Title AND ISNULL(f.RoutePath, N'') = ISNULL(o.RoutePath, N'')
                                                             AND f.Kind = 1 AND f.ParentId IS NULL))
    THROW 50004, 'A Parish.ModuleFeature row of the menu order (3, 100, 113, 300, 305, 311) is missing, moved or belongs to another page: run 054, 148, 335, 848, 853 and 889 first.', 1;

UPDATE f
SET f.SortOrder = o.SortOrder
FROM Parish.ModuleFeature AS f
     INNER JOIN @Order AS o ON o.Id = f.Id
WHERE f.SortOrder <> o.SortOrder;

COMMIT TRANSACTION;
GO

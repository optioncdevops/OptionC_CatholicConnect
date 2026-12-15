-- Owner request 2026-12-14: Family Profile is the first page of the My Family menu (300) of the Parish portal.
--   Parish.ModuleFeature SortOrder of the sub menus of 300, one distinct value each (before: 304 and 312 shared 3, 301 and 302 shared 12, so Family Profile
--   came fourth): 301 Family Profile 1, then the others in the order they showed before: 304 Certificate Requests 2, 312 Sacrament Applications 3,
--   306 Family Transfer 4, 302 Sacramental Records 5.
-- Only the order changes: no title, route, right or parent. A row that is missing (feature 312 before script 902) is skipped.
-- Depends on 848 (300 to 302), 853 (304), 855 (306) and 902 (312). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

UPDATE f
SET f.SortOrder = o.SortOrder
FROM Parish.ModuleFeature AS f
     INNER JOIN (VALUES (301, 1), (304, 2), (312, 3), (306, 4), (302, 5)) AS o (Id, SortOrder) ON o.Id = f.Id
WHERE f.ParentId = 300 AND f.SortOrder <> o.SortOrder;
GO

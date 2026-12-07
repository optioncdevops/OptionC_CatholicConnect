-- Seminary Portal (owner request 2026-12-02): the menu "Seminarians" becomes "User Details" (tabs Staff and Seminarians, route /user-details) and the
-- Administration menu "Staff And Rights" becomes "Staff Rights" (the user rights only; route /staff-rights unchanged).
-- Updates the existing Seminary.ModuleFeature rows by Id only: no row is added or deleted, the ids (3 and 12), Kind, Icon, SortOrder, Audience and
-- RequiresAdministration stay as seeded by 623, so Seminary.ModuleRight, the user rights and SeminaryFeature (API) keep working unchanged.
-- Re-runnable: the UPDATE changes a row only when its title or route differs.
-- Depends on 623_Seminary_Authentication.sql.

MERGE Seminary.ModuleFeature AS t
USING (VALUES (3,  N'User Details', N'/user-details'),
              (12, N'Staff Rights', N'/staff-rights'))
       AS s (Id, Title, RoutePath)
    ON t.Id = s.Id
WHEN MATCHED AND (t.Title <> s.Title OR ISNULL(t.RoutePath, N'') <> s.RoutePath) THEN
    UPDATE SET Title = s.Title, RoutePath = s.RoutePath;
GO

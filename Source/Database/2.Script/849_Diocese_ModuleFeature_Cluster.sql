-- Clusters (owner request 2026-12-08, script 848): the Diocese portal menu row 11 "Cluster" opens the new cluster screens at /clusters (was /mission-parishes, the
-- mission parish list). Only RoutePath changes; the title (Cluster, script 142), icon, order, parent and every Diocese.ModuleRight row of feature 11 stay as they are.
-- No procedure, no list, no new index: no plan check. Depends on 142. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

UPDATE Diocese.ModuleFeature
SET RoutePath = N'/clusters'
WHERE Id = 11 AND ISNULL(RoutePath, N'') <> N'/clusters';
GO

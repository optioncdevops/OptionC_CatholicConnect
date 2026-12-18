-- Two items leave the menu of the Parish portal (QA defects DEF-006, DEF-076 and DEF-051, owner decision 2026-12-16):
--   34 Cluster (/mission-parishes) and 19 Alerts (/alerts, a page that was never built; the alerts are a tab of the Communication Center).
-- IsActive = 0 only: the features, their rights and the data stay. The Cluster Dashboard (129) is not changed.
-- Depends on the menu seed of Parish.ModuleFeature. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

UPDATE Parish.ModuleFeature SET IsActive = 0 WHERE IsActive = 1 AND ((Id = 34 AND RoutePath = N'/mission-parishes') OR (Id = 19 AND RoutePath = N'/alerts'));
GO

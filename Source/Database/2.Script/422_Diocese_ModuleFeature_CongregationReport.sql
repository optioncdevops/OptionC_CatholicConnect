-- Religious Congregations, phase RC9 (Doc/Migration/ReligiousCongregation/README.md section 8, RC9 "Institute report replaced"): the Reports menu item 37 "Institute Report"
-- (/reports/institutes) read the retired Diocese.Institute (RC10, script 470). It becomes the Congregation Report: same feature id, so every Diocese.ModuleRight row of feature 37
-- is kept and the roles that had the Institute Report now have the Congregation Report. The `diocese` app serves /reports/congregations (tabs Summary, Away & Overdue,
-- Assignments Ending, Houses, Works); the Institute Report endpoints of ReportController stay (feature 37) but no menu item links them.
-- Only Title and RoutePath change; the row keeps its parent (31 Reports), kind, sort order and IsActive. No row is inserted or deleted.
-- Depends on: 008_Diocese_ModuleFeature.sql. Safe to run more than once (the second run changes 0 rows). Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Changed int;

UPDATE Diocese.ModuleFeature
SET Title = N'Congregation Report', RoutePath = N'/reports/congregations'
WHERE Id = 37 AND (Title <> N'Congregation Report' OR RoutePath IS NULL OR RoutePath <> N'/reports/congregations');
SET @Changed = @@ROWCOUNT;

PRINT CONCAT(N'Congregation Report menu (feature 37): rows changed ', @Changed, N'.');
GO

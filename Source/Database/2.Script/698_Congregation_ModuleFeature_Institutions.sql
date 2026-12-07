-- =============================================================================================================
-- Script      : 698_Congregation_ModuleFeature_Institutions.sql
-- Database    : optionccom_parish
-- Schema      : Congregation
-- Purpose     : Institutions, phase IN1 (the switch-over, Doc/Migration/Institution/README.md decision IN23): the
--               Congregation portal's "Works" menu entry becomes "Institutions" on the shared register
--               (dbo.Institution, kind 3 owned by a presence of the congregation).
--               Object changed: Congregation.ModuleFeature row Id 8 (CongregationFeature.Institutions, formerly Works):
--                 Title     Works   -> Institutions
--                 RoutePath /works  -> /institutions
--               The same feature id is kept, so every Congregation.ModuleRight row on feature 8 (Provincial
--               Read/Write by default, no Local Superior right) stays as it is. Icon, SortOrder and IsActive are not
--               touched. No procedure, no ActionId, no list: no plan check, no index relied on (primary key look-up).
-- Replaces    : the Title and RoutePath of feature 8 seeded by 441_Congregation_ModuleFeature.sql (not edited).
-- Run order   : after 441_Congregation_ModuleFeature.sql. Re-running 441 would set "Works" and /works again (its
--               MERGE writes the seeded values): run this script after it.
-- Undo        : UPDATE Congregation.ModuleFeature SET Title = N'Works', RoutePath = N'/works' WHERE Id = 8;
-- Depends on  : 441_Congregation_ModuleFeature.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- =============================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'Congregation.ModuleFeature', N'U') IS NULL
    THROW 50001, N'Congregation.ModuleFeature is missing: run 441_Congregation_ModuleFeature.sql first.', 1;

UPDATE Congregation.ModuleFeature
SET Title = N'Institutions',
    RoutePath = N'/institutions'
WHERE Id = 8
  AND (Title <> N'Institutions' OR ISNULL(RoutePath, N'') <> N'/institutions');
GO

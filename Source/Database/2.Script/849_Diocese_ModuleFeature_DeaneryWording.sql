-- Diocese menu wording (owner decision 2026-12-07): menu row 9 "Vicariate" (/vicariates) is shown as "Deanery". The id, the route, the rights and the API
-- feature stay as they are; code, routes and SQL names stay Vicariate.
-- Safe to run more than once (the update touches only a row that still has another title). Run with sqlcmd -I.
-- Note: re-running the older seed scripts 008 or 142 puts the old title back; run this script again after them.
IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 9 AND RoutePath = N'/vicariates')
    THROW 50005, 'Diocese.ModuleFeature 9 is not the vicariate menu: run 142_Diocese_ModuleFeature_SchoolMenu.sql first.', 1;
GO

UPDATE Diocese.ModuleFeature
SET Title = N'Deanery'
WHERE Id = 9
  AND Title <> N'Deanery';
GO

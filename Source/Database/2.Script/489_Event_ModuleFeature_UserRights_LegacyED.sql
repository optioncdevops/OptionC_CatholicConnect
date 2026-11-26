-- Event: the menu page "Role Rights" (Event.ModuleFeature 43, script 160) is renamed "User Rights" (owner request 2026-11-26). Only the title changes: the route
-- /role-rights, the API names and the tables keep their names. Run ONLY against optionccom_ed, after 160. Safe to run more than once. Run with sqlcmd -I.
SET NOCOUNT ON;

UPDATE Event.ModuleFeature SET Title = N'User Rights' WHERE Id = 43 AND Title <> N'User Rights';

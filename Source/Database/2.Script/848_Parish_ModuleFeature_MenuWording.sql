-- Parish menu wording (owner decision 2026-12-07): three menu rows get new titles; ids, routes, rights and the API features stay as they are.
--   32  "Vicariate"     -> "Deanery"         (/vicariate: the UI calls the vicariate a deanery; code, routes and SQL names stay Vicariate)
--   86  "Archive Users" -> "Disabled Users"  (/archived-members: the archived members and staff are shown as disabled)
--   102 "Groups"        -> "My Ministries"   (/ministry-groups: the councils, associations and communities of the signed-in user)
-- Safe to run more than once (each update touches only a row that still has another title). Run with sqlcmd -I.
-- Note: re-running the older seed scripts 054 or 148 puts the old titles back; run this script again after them.
IF (SELECT COUNT(*) FROM Parish.ModuleFeature WHERE Id IN (32, 86, 102)) <> 3
    THROW 50005, 'Parish.ModuleFeature rows 32, 86 and 102 are missing: run 148_Parish_ModuleFeature_OwnerMenu.sql first.', 1;
GO

UPDATE target
SET Title = source.Title
FROM Parish.ModuleFeature AS target
INNER JOIN (VALUES (32, N'Deanery'), (86, N'Disabled Users'), (102, N'My Ministries')) AS source (Id, Title) ON source.Id = target.Id
WHERE target.Title <> source.Title;
GO

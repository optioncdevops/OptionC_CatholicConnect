-- Pastor Message on the Member dashboard (owner request 2026-12-14): the Message from the Pastor block of the Spiritual Dashboard is drawn only for a role whose menu holds the
-- Pastor Message page (feature 91, /pastor-message), and the API checks the same right (FeatureAccess), so role 10 Member never saw it.
--
-- Parish.ModuleRight    role 10 Member Read Only (2) on feature 91: the default row (ParishId NULL) and one row for every parish that already holds its own rights for role 10.
--                       A right a parish already set for the Member (any value, including 0 = no access) is left as it is. The Member menu gets the read-only Pastor Message
--                       page under Communication; the Member cannot save (the write actions need Read/Write).
-- No table, procedure or index change.
-- Depends on: 004_dbo_Role.sql, 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 91 AND RoutePath = N'/pastor-message')
    THROW 50004, 'Parish.ModuleFeature 91 is not Pastor Message: run 054 and 148 first.', 1;

-- The default of the role.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 10, 91, 2
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = 10 AND mr.FeatureId = 91);

-- A parish that keeps its own rights for the Member.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT p.ParishId, 10, 91, 2
FROM (SELECT DISTINCT mr.ParishId FROM Parish.ModuleRight AS mr WHERE mr.RoleId = 10 AND mr.ParishId IS NOT NULL) AS p
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS x WHERE x.ParishId = p.ParishId AND x.RoleId = 10 AND x.FeatureId = 91);
GO

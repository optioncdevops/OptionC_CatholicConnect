-- Diocese portal: the Support page is removed (owner request of 2026-12-04). Menu feature 57 "Support" (route /support, added by script 142)
-- is deleted from Diocese.ModuleFeature, so it leaves the menu and the User Rights page, together with its rights: every Diocese.ModuleRight
-- row and every ParishAcutis.DioceseDefaultRight template row of feature 57 (both reference the feature by a foreign key, so they go first).
-- The Diocese API no longer forwards the legacy SecureMessage/SendMessage endpoint (LegacyDioceseEndpoints) and has no DioceseFeature.Support.
-- Id 57 stays unused: it is not given to another feature. Script 142 still lists row 57 in its MERGE; if 142 is run again, run this script after it.
-- No procedure, no list, no new index: no plan check. Depends on 008, 029, 142. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DELETE FROM Diocese.ModuleRight WHERE FeatureId = 57;

DELETE FROM ParishAcutis.DioceseDefaultRight WHERE FeatureId = 57;

DELETE FROM Diocese.ModuleFeature WHERE Id = 57 AND RoutePath = N'/support';

COMMIT TRANSACTION;
GO

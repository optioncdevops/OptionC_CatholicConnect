-- Parish.ModuleFeature: the menu entries outside the scope of the Parish Portal migration are deleted, with their rights (owner request
-- 2026-11-17: "remove the unused menu from the menu table, which are the menu not included in the scope"). Until now they were kept
-- inactive for their legacy ids (scripts 054 and 096), and a re-run of 054 made the dropped ones active again.
--   Dropped modules (Doc/Migration/ParishPortal/README.md P51 / P65): 25 Facility Management with 26 Buildings And Rooms, 27 Assets,
--     28 Request Form, 29 Maintenance; 62 Mass Requests; 75 Mass Requests (General Reports); 108 Budget.
--   Never active: 22 Community Impact (Giving), 23 Event, 24 Volunteer, 99 E-Forms (hand-overs to other systems), 35 Ordained Priests,
--     41 Commissions (no page in the legacy app), 107 Accounts & Payroll and the Accounting block 45 to 55 and 85.
-- Parish.ModuleRight rows of these features go first (foreign key FK_ParishModuleRight_ParishModuleFeature), then the children, then
-- the parents (self foreign key). 054_Parish_ModuleFeature.sql no longer seeds these rows (changed the same day), so a re-run of 054
-- does not bring them back; 096_Parish_DroppedMenuFeatures.sql finds nothing to change after this script.
-- The legacy ids are not reused: a module brought back later gets its row (with the same id) in a new script.
-- No procedure reads these ids (ParishFeature in the Parish API lost the matching members the same day). No list procedure is added or
-- changed: no plan check.
-- Depends on: 054_Parish_ModuleFeature.sql, 096_Parish_DroppedMenuFeatures.sql. Safe to run more than once. Run with sqlcmd -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @Remove TABLE (Id int NOT NULL PRIMARY KEY);
INSERT INTO @Remove (Id) VALUES
    (22), (23), (24), (25), (26), (27), (28), (29), (35), (41), (45), (46), (47), (48), (49), (50), (51), (52), (53), (54), (55),
    (62), (75), (85), (99), (107), (108);

-- A feature that stays must not hang under one that goes.
IF EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.ParentId IN (SELECT Id FROM @Remove) AND f.Id NOT IN (SELECT Id FROM @Remove))
    THROW 50120, 'A feature that is kept is a child of a feature to delete: nothing was changed.', 1;

BEGIN TRANSACTION;

DELETE mr
FROM Parish.ModuleRight AS mr
WHERE mr.FeatureId IN (SELECT Id FROM @Remove);

DELETE f
FROM Parish.ModuleFeature AS f
WHERE f.Id IN (SELECT Id FROM @Remove)
  AND f.ParentId IS NOT NULL;

DELETE f
FROM Parish.ModuleFeature AS f
WHERE f.Id IN (SELECT Id FROM @Remove);

COMMIT TRANSACTION;
GO

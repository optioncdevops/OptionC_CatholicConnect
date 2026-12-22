-- Parish codes start at 1000 (owner request 2026-12-22): the number of an automatic code (prefix + number, Parish.CodeCounter) is 1000 or more. A parish that already
-- gave codes keeps them; its next code is 1000 when its counter is below 999, else the next number as before.
--
-- How: every procedure that gives a code (usp_Family_Manage, usp_Member_Manage, usp_Staff_Manage, usp_Household_Manage, the six register procedures, the imports,
-- usp_Registration_Manage, usp_FamilyFormation_Manage; 18 in all) starts a missing counter row at 1 (or at the count of an import batch). That branch runs only when
-- the parish has no row for the kind, so the procedures are not re-created: this script makes sure the row always exists, at 999 or more.
--   1. Parish.CodeCounter       every parish (dbo.Parish) gets a row at 999 for each kind below it lacks; a row below 999 is raised to 999. A row at 999 or more is
--                               not changed.
--   2. dbo.TR_Parish_CodeCounter NEW trigger, AFTER INSERT on dbo.Parish: a new parish gets the same rows at 999, whichever procedure created it
--                               (Diocese.usp_Parish_Manage, Diocese.usp_ParishImport_Manage, Diocese.usp_MissionParish_Manage, Parish.usp_MissionParish_Manage,
--                               ParishAcutis.usp_Parish_Manage). The trigger is in the schema of its table (dbo); it writes only Parish.CodeCounter.
-- Kinds (the @...Kind constants of the procedures): 1 Family, 2 Member, 3 Staff, 4 Baptism, 5 Eucharist, 6 Confirmation, 7 Matrimony, 8 Anointing Of The Sick,
-- 9 Funeral, 11 Household. Not changed: 10 Custom Report and 12-14 the request numbers (Certificate, Family Transfer, Family Formation), which are not profile or
-- register codes.
-- A parish that uses manual codes (Parish.ParishSetting) does not read its counter; the rows only wait for a switch to automatic codes.
-- Depends on: 064_Parish_People.sql (Parish.CodeCounter, CK_ParishCodeCounter_CodeKind 1-14), dbo.Parish. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @StartBefore int = 999;
DECLARE @Kinds TABLE (CodeKind tinyint NOT NULL PRIMARY KEY);
INSERT INTO @Kinds (CodeKind) VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (11);

UPDATE c
SET c.LastNumber = @StartBefore
FROM Parish.CodeCounter AS c
     INNER JOIN @Kinds AS k ON k.CodeKind = c.CodeKind
WHERE c.LastNumber < @StartBefore;

INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber)
SELECT p.Id, k.CodeKind, @StartBefore
FROM dbo.Parish AS p
     CROSS JOIN @Kinds AS k
WHERE NOT EXISTS (SELECT 1 FROM Parish.CodeCounter AS c WHERE c.ParishId = p.Id AND c.CodeKind = k.CodeKind);

COMMIT TRANSACTION;
GO

CREATE OR ALTER TRIGGER dbo.TR_Parish_CodeCounter ON dbo.Parish
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- A new parish starts every code kind at 999, so its first automatic code is 1000 (script 950).
    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber)
    SELECT i.Id, k.CodeKind, 999
    FROM inserted AS i
         CROSS JOIN (VALUES (CAST(1 AS tinyint)), (2), (3), (4), (5), (6), (7), (8), (9), (11)) AS k (CodeKind)
    WHERE NOT EXISTS (SELECT 1 FROM Parish.CodeCounter AS c WHERE c.ParishId = i.Id AND c.CodeKind = k.CodeKind);
END
GO

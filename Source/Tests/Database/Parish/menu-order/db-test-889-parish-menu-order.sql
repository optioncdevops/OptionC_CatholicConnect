-- Check of script 889 (Parish menu order, owner request 2026-12-10): reads Parish.ModuleFeature the way the sidebar does (`buildNav`: SortOrder, then Id;
-- a header starts a section; a Kind 2 row is drawn only under a Kind 1 row without a route) and proves the new places. Read only: nothing is written.
-- Run on the development database after script 889 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-889-parish-menu-order.sql
SET NOCOUNT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);

-- The top-level rows (headers and main menu items) in sidebar order.
DECLARE @Top TABLE (Pos int NOT NULL, Id int NOT NULL PRIMARY KEY);
INSERT INTO @Top (Pos, Id)
SELECT ROW_NUMBER() OVER (ORDER BY f.SortOrder, f.Id), f.Id FROM Parish.ModuleFeature AS f WHERE f.IsActive = 1 AND f.Kind IN (0, 1);

DECLARE @PosHeader int = (SELECT Pos FROM @Top WHERE Id = 30), @Pos360 int = (SELECT Pos FROM @Top WHERE Id = 111),
        @PosReg int = (SELECT Pos FROM @Top WHERE Id = 3), @PosCert int = (SELECT Pos FROM @Top WHERE Id = 305),
        @PosPeople int = (SELECT Pos FROM @Top WHERE Id = 4), @PosFormation int = (SELECT Pos FROM @Top WHERE Id = 308);

INSERT INTO @Results (Name, Pass) SELECT N'1 Parish 360 View stays above the Parish header', CASE WHEN @Pos360 < @PosHeader THEN 1 ELSE 0 END;
-- Checks 2 and 3: script 891 (2026-12-11) moved New Registrations and Certificate Approvals from the top of the Parish section to after Community Directory;
-- their exact place is checked by db-test-891, here only that they stay in the Parish section, together.
INSERT INTO @Results (Name, Pass) SELECT N'2 New Registrations is under the Parish header, above People', CASE WHEN @PosReg > @PosHeader AND @PosReg < @PosPeople THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'3 Certificate Approvals follows New Registrations', CASE WHEN @PosCert = @PosReg + 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'4 Family Formations is the item right after People', CASE WHEN @PosFormation = @PosPeople + 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'5 no other header between the Parish header and People',
    CASE WHEN NOT EXISTS (SELECT 1 FROM @Top AS t INNER JOIN Parish.ModuleFeature AS f ON f.Id = t.Id WHERE f.Kind = 0 AND t.Pos > @PosHeader AND t.Pos < @PosFormation) THEN 1 ELSE 0 END;

-- The People folder: Households before Families.
INSERT INTO @Results (Name, Pass)
SELECT N'6 Households comes before Families in the People folder',
    CASE WHEN (SELECT r.Rn FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Rn FROM Parish.ModuleFeature WHERE ParentId = 4 AND IsActive = 1) AS r WHERE r.Id = 303)
            < (SELECT r.Rn FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Rn FROM Parish.ModuleFeature WHERE ParentId = 4 AND IsActive = 1) AS r WHERE r.Id = 5)
         THEN 1 ELSE 0 END;

-- Family Transfers: a rights row of the Families page, never drawn, rights kept.
INSERT INTO @Results (Name, Pass)
SELECT N'7 Family Transfers is a Kind 2 row under Families, no icon, route kept',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 307 AND ParentId = 5 AND Kind = 2 AND Icon IS NULL AND RoutePath = N'/family-transfers' AND IsActive = 1) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'8 its parent Families is a page (Kind 2 with a route), so the sidebar does not draw it',
    CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 5 AND Kind = 2 AND RoutePath = N'/families') THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'9 the default rights of Family Transfers are still there (roles 1, 6, 7, 11, 12)',
    CASE WHEN (SELECT COUNT(*) FROM Parish.ModuleRight WHERE FeatureId = 307 AND ParishId IS NULL AND RoleId IN (1, 6, 7, 11, 12)) = 5 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'10 in the User Rights order Family Transfers follows Families directly',
    CASE WHEN (SELECT r.Rn FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Rn FROM Parish.ModuleFeature WHERE IsActive = 1) AS r WHERE r.Id = 307)
            = (SELECT r.Rn FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Rn FROM Parish.ModuleFeature WHERE IsActive = 1) AS r WHERE r.Id = 5) + 1
         THEN 1 ELSE 0 END;

SELECT No, Name, CASE Pass WHEN 1 THEN 'PASS' ELSE 'FAIL' END AS Result FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(*) AS Total FROM @Results;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-889: a check failed.', 1;

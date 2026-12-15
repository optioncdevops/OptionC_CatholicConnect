-- Check of script 891 (New Registrations and Certificate Approvals next to Community Directory, owner request 2026-12-11): reads Parish.ModuleFeature the way
-- the sidebar does (`buildNav`: SortOrder, then Id; only headers and main menu items are top-level) and proves the new places. Read only: nothing is written.
-- Run on the development database after script 891 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-891-registrations-near-directory.sql
SET NOCOUNT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);

DECLARE @Top TABLE (Pos int NOT NULL, Id int NOT NULL PRIMARY KEY);
INSERT INTO @Top (Pos, Id)
SELECT ROW_NUMBER() OVER (ORDER BY f.SortOrder, f.Id), f.Id FROM Parish.ModuleFeature AS f WHERE f.IsActive = 1 AND f.Kind IN (0, 1);

DECLARE @PosHeader int = (SELECT Pos FROM @Top WHERE Id = 30), @PosInstitute int = (SELECT Pos FROM @Top WHERE Id = 38),
        @PosInstitutions int = (SELECT Pos FROM @Top WHERE Id = 100), @PosCongregations int = (SELECT Pos FROM @Top WHERE Id = 113),
        @PosMyFamily int = (SELECT Pos FROM @Top WHERE Id = 300), @PosDirectory int = (SELECT Pos FROM @Top WHERE Id = 311),
        @PosReg int = (SELECT Pos FROM @Top WHERE Id = 3), @PosCert int = (SELECT Pos FROM @Top WHERE Id = 305),
        @PosPeople int = (SELECT Pos FROM @Top WHERE Id = 4);

INSERT INTO @Results (Name, Pass) SELECT N'1 Community Directory exists on this database (row 311)', CASE WHEN @PosDirectory IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'2 New Registrations comes right after Community Directory', CASE WHEN @PosReg = @PosDirectory + 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'3 Certificate Approvals follows New Registrations', CASE WHEN @PosCert = @PosReg + 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'4 People comes right after Certificate Approvals', CASE WHEN @PosPeople = @PosCert + 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'5 Institute, Institutions, Religious Congregations, My Family, Community Directory keep their order, one after another',
    CASE WHEN @PosInstitutions = @PosInstitute + 1 AND @PosCongregations = @PosInstitutions + 1 AND @PosMyFamily = @PosCongregations + 1
              AND @PosDirectory = @PosMyFamily + 1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'6 both moved rows are still in the Parish section (after its header)', CASE WHEN @PosReg > @PosHeader AND @PosCert > @PosHeader THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'7 no other header between the Parish header and People',
    CASE WHEN NOT EXISTS (SELECT 1 FROM @Top AS t INNER JOIN Parish.ModuleFeature AS f ON f.Id = t.Id WHERE f.Kind = 0 AND t.Pos > @PosHeader AND t.Pos < @PosPeople) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'8 the My Family folder keeps its children (Family Profile, Sacramental Records, My Parish Profile, Certificate Requests, Family Transfer)',
    CASE WHEN (SELECT COUNT(*) FROM Parish.ModuleFeature WHERE ParentId = 300 AND IsActive = 1 AND Id IN (301, 302, 304, 306, 310)) = 5 THEN 1 ELSE 0 END;

SELECT No, Name, CASE Pass WHEN 1 THEN 'PASS' ELSE 'FAIL' END AS Result FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(*) AS Total FROM @Results;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-891: a check failed.', 1;

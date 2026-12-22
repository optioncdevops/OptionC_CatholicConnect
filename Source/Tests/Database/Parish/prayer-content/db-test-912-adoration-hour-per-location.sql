-- Database test of script 912 (defect DEF-083): Parish.usp_AdorationHour_Manage and the index UX_AdorationHour_Slot treat an adoration hour as unique per parish, date, start hour AND location.
-- Cases: the index has the four key columns; the same hour on the same date saves at a second location (Chapel A then Chapel B) and is listed as two rows; the same location again is still a duplicate
-- (0 added), also with different case or spaces around the location; a range skips only the hours that exist at that location; a change onto a taken slot of the same location answers -1, onto a free
-- location answers the id; another parish may hold the same slot; a deleted slot can be added again.
-- Run it AFTER 911 and 912 (a server that has only 858 or 911 FAILS the first cases, which is the point: that is the DEF-083 symptom).
-- Fictional data (a temporary diocese, two parishes, one user). Nothing is left behind: one transaction that is rolled back. The results are kept in a table VARIABLE (a rollback does not undo it).
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -i db-test-912-adoration-hour-per-location.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @d int, @p int, @p2 int, @uS int, @day date = DATEADD(DAY, 5, CAST(SYSUTCDATETIME() AS date)), @idA int, @idB int, @idC int;

-- The index: four key columns, the last one Location -----------------------------------------------------------------------------------------------------------------
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'index UX_AdorationHour_Slot: key columns in order', N'ParishId, AdorationDate, StartHour, Location',
       ISNULL(STUFF((SELECT N', ' + c.name FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                     INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                     WHERE i.name = N'UX_AdorationHour_Slot' AND i.object_id = OBJECT_ID(N'Parish.AdorationHour') AND ic.is_included_column = 0 ORDER BY ic.key_ordinal FOR XML PATH(N'')), 1, 2, N''), N'(index missing)');

BEGIN TRANSACTION;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Adoration Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTAH1', N'ZZ Adoration Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTAH2', N'ZZ Adoration Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.ah.staff@test.local', 0x01, N'Sam', N'Staff', 7);
SET @uS = SCOPE_IDENTITY();

-- The DEF-083 case: 3 PM at Chapel A, then 3 PM at Chapel B on the same date ----------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel A';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'add 3 PM at Chapel A -> 1 hour added', N'1', CAST(Result AS nvarchar(10)) FROM @x;
SELECT @idA = Id FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 15 AND Location = N'QA-TEST Chapel A' AND IsDeleted = 0;

DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel B';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'DEF-083: add the same 3 PM, same date, at Chapel B -> 1 hour added (not "already exist")', N'1', CAST(Result AS nvarchar(10)) FROM @x;
SELECT @idB = Id FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 15 AND Location = N'QA-TEST Chapel B' AND IsDeleted = 0;

INSERT INTO @r (CaseName, Expected, Actual) SELECT N'both locations are stored as their own rows for the date and hour', N'2 | 2',
    CONCAT(COUNT(1), N' | ', COUNT(DISTINCT Location)) FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 15 AND IsDeleted = 0;

-- The list shows both (ActionId 1 returns two result sets, so it is printed; expected: two rows, Chapel A and Chapel B, TotalCount 2) -------------------------------
PRINT N'-- list of the parish, search "QA-TEST" (expected: two rows, QA-TEST Chapel A and QA-TEST Chapel B, then TotalCount 2)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @PageNumber = 1, @PageSize = 10, @Search = N'QA-TEST';

-- The same location is still a duplicate ---------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel A';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'add 3 PM at Chapel A again -> 0 (still a duplicate)', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel B';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'add 3 PM at Chapel B again -> 0 (still a duplicate)', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'   QA-TEST Chapel A  ';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'add 3 PM at " QA-TEST Chapel A " (spaces around) -> 0, the location is compared trimmed', N'0', CAST(Result AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'no location is stored with leading or trailing spaces', N'0', CAST(COUNT(1) AS nvarchar(10))
FROM Parish.AdorationHour WHERE ParishId = @p AND Location <> LTRIM(RTRIM(Location));

-- A range skips only the hours that exist at that location ---------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 17, @Location = N'QA-TEST Chapel A';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'range 3 PM to 5 PM at Chapel A -> 2 added (3 PM exists there, 4 PM and 5 PM are new)', N'2', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 17, @Location = N'QA-TEST Chapel C';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'range 3 PM to 5 PM at Chapel C -> 3 added (nothing exists there)', N'3', CAST(Result AS nvarchar(10)) FROM @x;
SELECT @idC = Id FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 16 AND Location = N'QA-TEST Chapel C' AND IsDeleted = 0;

-- Change (ActionId 2 with an Id) -----------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @idB, @DayDate = @day, @StartHour = 15, @Location = N'QA-TEST Chapel A';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'change Chapel B 3 PM onto the slot of Chapel A 3 PM -> -1 (slot taken)', N'-1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @idC, @DayDate = @day, @StartHour = 16, @Location = N'QA-TEST Chapel B';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'change Chapel C 4 PM to Chapel B 4 PM (free there) -> the id', N'1', CAST(CASE WHEN Result = @idC THEN 1 ELSE 0 END AS nvarchar(10)) FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'the changed row holds the new location and the updater', N'QA-TEST Chapel B | 1', CONCAT(Location, N' | ', CASE WHEN UpdatedBy = @uS THEN 1 ELSE 0 END)
FROM Parish.AdorationHour WHERE Id = @idC;

-- Another parish and a deleted slot --------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel A';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'another parish may hold the same date, hour and location -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @idB;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'delete Chapel B 3 PM -> 1 (soft)', N'1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = 15, @Location = N'QA-TEST Chapel B';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'a deleted slot can be added again at Chapel B -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;

ROLLBACK TRANSACTION;

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
SELECT CASE WHEN EXISTS (SELECT 1 FROM @r WHERE Pass = 'FAIL') THEN N'FAIL: DEF-083 is NOT fixed on this database (run 911 then 912)' ELSE N'PASS: DEF-083 is fixed on this database' END AS Verdict;
GO

-- The unknown action still ends in a THROW (runs after the rollback) -----------------------------------------------------------------------------------------------
BEGIN TRY
    EXEC Parish.usp_AdorationHour_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    SELECT N'unknown ActionId -> THROW' AS CaseName, N'THROW' AS Expected, N'no error' AS Actual, 'FAIL' AS Pass;
END TRY
BEGIN CATCH
    SELECT N'unknown ActionId -> THROW' AS CaseName, N'50001' AS Expected, CAST(ERROR_NUMBER() AS nvarchar(10)) AS Actual, CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass' ELSE 'FAIL' END AS Pass;
END CATCH
GO

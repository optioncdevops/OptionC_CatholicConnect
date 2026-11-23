-- Database cases of script 470 (phase RC1, decision RC10): the retirement of Diocese.Institute. The development database has no live institute, so the conversion is proven
-- here on fictional rows inside ONE transaction that is rolled back at the end; no row stays.
-- The script itself is run twice through sqlcmd :r (its own BEGIN / COMMIT TRANSACTION only lowers @@TRANCOUNT inside the outer transaction, so the final ROLLBACK undoes
-- it). Its GO ends the batch, so the ids and the assertion log live in # tables. Feature 12 is set back to active first, so the test also proves the menu step.
-- Run FROM THE REPOSITORY ROOT (the :r path is relative to the working directory):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i Source\Tests\Database\ReligiousCongregation\phase-1-details-houses-parishes-documents\db-test-470-institute-retire.sql
--   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

CREATE TABLE #log (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL);
CREATE TABLE #ids (Name nvarchar(50) PRIMARY KEY, Id int);

DECLARE @d int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC1 Institute Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO #ids VALUES (N'Diocese', @d);
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@d, N'ZZM1', N'ZZ RC1 Inst Men', 1);       INSERT INTO #ids VALUES (N'I1', SCOPE_IDENTITY());
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@d, N'ZZW1', N'ZZ RC1 Inst Women', 2);     INSERT INTO #ids VALUES (N'I2', SCOPE_IDENTITY());
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy, IsActive) VALUES (@d, N'ZZM2', N'ZZ RC1 Inst Inactive', 1, 0); INSERT INTO #ids VALUES (N'I3', SCOPE_IDENTITY());
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy, IsDeleted) VALUES (@d, N'ZZM3', N'ZZ RC1 Inst Deleted', 1, 1); INSERT INTO #ids VALUES (N'I4', SCOPE_IDENTITY());
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@d, N'ZZM4', N'ZZ RC1 Inst Pending', 1);   INSERT INTO #ids VALUES (N'I5', SCOPE_IDENTITY());
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@d, N'ZZW2', N'ZZ RC1 Inst Present', 2);   INSERT INTO #ids VALUES (N'I6', SCOPE_IDENTITY());
INSERT INTO Diocese.Institute (DioceseId, Code, Name, ManageBy) VALUES (@d, N'ZZM5', N'ZZ RC1 Inst Other Type', 1); INSERT INTO #ids VALUES (N'I7', SCOPE_IDENTITY());
-- a pending request of the same diocese, type and name as I5; a pending request of the same name as I7 but of the other type; a women master named as I6, present in the diocese
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status) VALUES (@d, 1, N'ZZ RC1 Inst Pending', 1);
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status) VALUES (@d, 2, N'ZZ RC1 Inst Other Type', 1);
DECLARE @c int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (2, N'ZZ RC1 Inst Present', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId) VALUES (@d, @c);

-- the menu step must have something to do, and the rights of feature 12 are counted before
UPDATE Diocese.ModuleFeature SET IsActive = 1 WHERE Id = 12;
INSERT INTO #ids VALUES (N'Rights12', (SELECT COUNT(1) FROM Diocese.ModuleRight WHERE FeatureId = 12));
INSERT INTO #ids VALUES (N'RequestsBefore', (SELECT COUNT(1) FROM dbo.CongregationRequest));
GO

:r Source\Database\2.Script\470_Diocese_Institute_Retire.sql

DECLARE @d int = (SELECT Id FROM #ids WHERE Name = N'Diocese');
INSERT INTO #ids VALUES (N'RequestsAfterRun1', (SELECT COUNT(1) FROM dbo.CongregationRequest));
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I1 four requests inserted (men, women, inactive, same name of the other type)',
    (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE LegacyInstituteId IN (SELECT Id FROM #ids WHERE Name IN (N'I1', N'I2', N'I3', N'I7'))), 4);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I2 the run inserted exactly four rows',
    (SELECT Id FROM #ids WHERE Name = N'RequestsAfterRun1') - (SELECT Id FROM #ids WHERE Name = N'RequestsBefore'), 4);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I3 each request: pending, diocese, type = ManageBy, name, abbreviation = code, no user, notes name the code',
    (SELECT COUNT(1) FROM dbo.CongregationRequest AS r INNER JOIN Diocese.Institute AS i ON i.Id = r.LegacyInstituteId
     WHERE r.Status = 1 AND r.DioceseId = @d AND r.CongregationType = i.ManageBy AND r.Name = i.Name AND r.Abbreviation = i.Code AND r.RequestedBy IS NULL
       AND r.Notes LIKE N'%' + i.Code + N'%' AND r.CongregationId IS NULL AND r.IsDeleted = 0), 4);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I4 the deleted institute is skipped',
    (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE LegacyInstituteId = (SELECT Id FROM #ids WHERE Name = N'I4')), 0);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I5 the institute with a pending request of the same name is skipped',
    (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE LegacyInstituteId = (SELECT Id FROM #ids WHERE Name = N'I5')), 0);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I6 the institute whose congregation is already present is skipped',
    (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE LegacyInstituteId = (SELECT Id FROM #ids WHERE Name = N'I6')), 0);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I7 the Institutes menu (feature 12) is hidden', (SELECT CAST(IsActive AS int) FROM Diocese.ModuleFeature WHERE Id = 12), 0);
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I8 the rights of feature 12 are kept',
    (SELECT COUNT(1) FROM Diocese.ModuleRight WHERE FeatureId = 12), (SELECT Id FROM #ids WHERE Name = N'Rights12'));
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I9 the Institute rows are kept (none deleted or changed)',
    (SELECT COUNT(1) FROM Diocese.Institute WHERE DioceseId = @d AND ((IsDeleted = 0 AND Name <> N'ZZ RC1 Inst Deleted') OR (IsDeleted = 1 AND Name = N'ZZ RC1 Inst Deleted'))), 7);
-- the API access check does not read ModuleFeature.IsActive: an account with a right on 12 keeps it
DECLARE @u int, @ud int, @ur int, @expected int;
DECLARE @actual TABLE (AccessRight tinyint);
SELECT TOP (1) @u = u.Id, @ud = u.DioceseId, @ur = u.PrimaryRoleId, @expected = mr.AccessRight
FROM dbo.UserDetails AS u
INNER JOIN Diocese.ModuleRight AS mr ON mr.DioceseId = u.DioceseId AND mr.RoleId = u.PrimaryRoleId AND mr.FeatureId = 12 AND mr.AccessRight IN (1, 2)
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1
ORDER BY u.Id;
INSERT INTO @actual EXEC Diocese.usp_ModuleRight_GetAccess @DioceseId = @ud, @UserId = @u, @RoleId = @ur, @FeatureId = 12;
INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I10 the access check still answers the right on feature 12 (the Institutes API keeps working)', (SELECT AccessRight FROM @actual), @expected);
GO

:r Source\Database\2.Script\470_Diocese_Institute_Retire.sql

INSERT INTO #log (CaseName, Actual, Expected) VALUES (N'I11 a second run inserts nothing',
    (SELECT COUNT(1) FROM dbo.CongregationRequest), (SELECT Id FROM #ids WHERE Name = N'RequestsAfterRun1'));

PRINT '--- Assertions';
SELECT No, CaseName, Actual, Expected, CASE WHEN Actual = Expected THEN N'Pass' ELSE N'FAIL' END AS Outcome FROM #log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Actual = Expected THEN 1 ELSE 0 END) AS Passed FROM #log;

ROLLBACK TRANSACTION;
GO

-- after the rollback: feature 12 keeps its committed state (hidden by script 470 on the development database) and no test row is left
SELECT (SELECT CAST(IsActive AS int) FROM Diocese.ModuleFeature WHERE Id = 12) AS Feature12IsActive,
       (SELECT COUNT(1) FROM Diocese.Institute WHERE Name LIKE N'ZZ RC1%') AS LeftoverInstitutes,
       (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE Name LIKE N'ZZ RC1%') AS LeftoverRequests,
       (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC1%') AS LeftoverMasters,
       (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC1%') AS LeftoverDioceses;
GO

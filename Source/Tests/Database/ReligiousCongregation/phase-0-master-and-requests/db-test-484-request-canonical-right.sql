-- Database cases of scripts 483 and 484 (owner decision 2026-11-24, option A): a diocese states the canonical right, the form and (men) Clerical Or Lay in its request, and
-- Approve As New creates the master with them; a Diocesan master gets the requesting diocese as its home diocese. A request that states nothing is approved as Pontifical /
-- Religious Institute as before; Clerical Or Lay on a women's request is refused (-93). Linking to an existing master leaves the master unchanged.
-- Everything runs inside ONE transaction on fictional rows and is rolled back at the end; no row stays. A Pass / FAIL line per case and a summary.
-- Run (after 483 and 484): sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-484-request-canonical-right.sql   (the password only through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @a TABLE (Result int, CongregationId int NULL, PresenceId int NULL);
DECLARE @v int, @diocese int, @rq1 int, @rq2 int, @rq3 int, @rq4 int, @c1 int, @c2 int, @c3 int, @c4 int;

SET @diocese = (SELECT TOP (1) Id FROM dbo.Diocese WHERE IsDeleted = 0 ORDER BY Id);

-- ===== 484 action 1: insert with the new values =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @diocese, @CongregationType = 1, @Name = N'ZZ QA484 Diocesan Brothers',
    @Abbreviation = N'ZZD', @CanonicalRight = 2, @InstituteForm = 2, @IsClerical = 0, @CreatedBy = 1;
SELECT @rq1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'R1 men request, Diocesan, Society Of Apostolic Life, Lay', @rq1, 1);
SELECT @v = CASE WHEN CanonicalRight = 2 AND InstituteForm = 2 AND IsClerical = 0 THEN 1 ELSE 0 END FROM dbo.CongregationRequest WHERE Id = @rq1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R2 the request row stores right 2, form 2, Lay', @v, 1);

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @diocese, @CongregationType = 1, @Name = N'ZZ QA484 Unstated Fathers', @CreatedBy = 1;
SELECT @rq2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'R3 men request without the new values (older caller)', @rq2, 1);
SELECT @v = CASE WHEN CanonicalRight IS NULL AND InstituteForm IS NULL AND IsClerical IS NULL THEN 1 ELSE 0 END FROM dbo.CongregationRequest WHERE Id = @rq2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R4 the values stay NULL (not stated)', @v, 1);

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @diocese, @CongregationType = 2, @Name = N'ZZ QA484 Clerical Sisters',
    @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 1, @CreatedBy = 1;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R5 women request with Clerical Or Lay is refused', @v, -93);
SELECT @v = COUNT(1) FROM dbo.CongregationRequest WHERE Name = N'ZZ QA484 Clerical Sisters';
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R6 no row was stored for the refused request', @v, 0);

-- XACT_ABORT is off for this one statement, so the CHECK error ends the statement only and the test transaction stays usable.
SET XACT_ABORT OFF;
BEGIN TRY
    INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status, IsClerical) VALUES (@diocese, 2, N'ZZ QA484 Constraint Sisters', 1, 0);
    SET @v = 0;
END TRY
BEGIN CATCH
    SET @v = CASE WHEN ERROR_NUMBER() = 547 THEN 1 ELSE -ERROR_NUMBER() END;
END CATCH
SET XACT_ABORT ON;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'R7 CK_CongregationRequest_IsClerical refuses a direct insert of a women row with IsClerical', @v, 1);

DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @diocese, @CongregationType = 2, @Name = N'ZZ QA484 Diocesan Sisters',
    @CanonicalRight = 2, @InstituteForm = 1, @CreatedBy = 1;
SELECT @rq3 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'R8 women request, Diocesan, Religious Institute', @rq3, 1);

-- ===== 484 action 3: approve as new =====
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rq1, @UpdatedBy = 2;
SELECT @v = Result, @c1 = CongregationId FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A1 approve the Diocesan men request as new', @v, 1);
SELECT @v = CASE WHEN CanonicalRight = 2 AND HomeDioceseId = @diocese AND InstituteForm = 2 AND IsClerical = 0 THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = @c1;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A2 the master is Diocesan, home diocese = requesting diocese, form 2, Lay', @v, 1);

DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rq2, @UpdatedBy = 2;
SELECT @v = Result, @c2 = CongregationId FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A3 approve the request without the new values as new', @v, 1);
SELECT @v = CASE WHEN CanonicalRight = 1 AND HomeDioceseId IS NULL AND InstituteForm = 1 AND IsClerical IS NULL THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = @c2;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A4 the master is Pontifical / Religious Institute as before (no home diocese, Clerical Or Lay not set)', @v, 1);

DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rq3, @UpdatedBy = 2;
SELECT @v = Result, @c3 = CongregationId FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A5 approve the Diocesan women request as new', @v, 1);
SELECT @v = CASE WHEN CanonicalRight = 2 AND HomeDioceseId = @diocese AND InstituteForm = 1 AND IsClerical IS NULL THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = @c3;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'A6 the women master is Diocesan with the home diocese, IsClerical NULL', @v, 1);

-- ===== 484 action 3: link to an existing master leaves it unchanged =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ QA484 Existing Order', @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 1, @CreatedBy = 1;
SELECT @c4 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L1 an existing Pontifical master', @c4, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationRequest_Manage @ActionId = 1, @DioceseId = @diocese, @CongregationType = 1, @Name = N'ZZ QA484 Link Request',
    @CanonicalRight = 2, @InstituteForm = 2, @IsClerical = 0, @CreatedBy = 1;
SELECT @rq4 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'L2 a Diocesan request to link', @rq4, 1);
DELETE FROM @a; INSERT INTO @a EXEC dbo.usp_CongregationRequest_Manage @ActionId = 3, @Id = @rq4, @CongregationId = @c4, @UpdatedBy = 2;
SELECT @v = Result FROM @a; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L3 link the request to the existing master', @v, 1);
SELECT @v = CASE WHEN CanonicalRight = 1 AND HomeDioceseId IS NULL AND InstituteForm = 1 AND IsClerical = 1 THEN 1 ELSE 0 END FROM dbo.Congregation WHERE Id = @c4;
INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'L4 the linked master keeps its right, form and Clerical Or Lay', @v, 1);

PRINT '--- G1 get by id of the Diocesan men request: CanonicalRight 2, InstituteForm 2, IsClerical 0 at the end of result 1';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 6, @Id = @rq1;
PRINT '--- G2 list, search ZZ QA484: CanonicalRight, InstituteForm, IsClerical at the end of each row (NULLs for Unstated Fathers)';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 5, @Search = N'ZZ QA484';

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ QA484%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.CongregationRequest WHERE Name LIKE N'ZZ QA484%') AS LeftoverRequests;
GO

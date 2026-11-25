-- Database cases of scripts 480 and 481 (QA fix 2026-11-23): the Congregation portal accounts (dbo.CongregationUser) count as a use of the master and of a province.
-- dbo.usp_Congregation_Manage version 3: the type is locked while the congregation has a portal account; the delete is refused while it has an ACTIVE one.
-- dbo.usp_CongregationProvince_Manage version 2: the delete is refused while an ACTIVE account of the province exists.
-- Everything runs inside ONE transaction on fictional rows and is rolled back at the end; no row stays. Single-result actions are asserted (a Pass / FAIL line per case and a
-- summary); the list InUse flags are printed with the expected value in the PRINT line.
-- Run (after 480 and 481): sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-480-congregation-in-use.sql   (the password only through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @log TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Actual int NULL, Expected int NULL, Positive bit NOT NULL DEFAULT (0));
DECLARE @r TABLE (Result int);
DECLARE @d2 TABLE (Result int, PreviousLogoFileName nvarchar(255));
DECLARE @v int, @c1 int, @c2 int, @p1 int, @u1 int, @u2 int;

-- A men's congregation with a province and its Provincial; a second one without provinces and a Provincial of the whole congregation.
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ QA480 Society One', @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 1, @CreatedBy = 1;
SELECT @c1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S1 insert congregation one', @c1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 1, @CongregationType = 1, @Name = N'ZZ QA480 Society Two', @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 0, @CreatedBy = 1;
SELECT @c2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S2 insert congregation two', @c2, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 1, @CongregationId = @c1, @Name = N'ZZ QA480 Province', @CreatedBy = 1;
SELECT @p1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S3 insert province of congregation one', @p1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c1, @PortalRole = 1, @ProvinceId = @p1, @FirstName = N'Zzqa', @LastName = N'Zzfoureighty', @Email = N'zz.qa480.one@example.org', @Password = N'Zz!Qa480Test1', @CreatedBy = 1;
SELECT @u1 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S4 Provincial of the province', @u1, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 1, @CongregationId = @c2, @PortalRole = 1, @ProvinceId = NULL, @FirstName = N'Zzqa', @LastName = N'Zzfoureighty', @Email = N'zz.qa480.two@example.org', @Password = N'Zz!Qa480Test1', @CreatedBy = 1;
SELECT @u2 = Result FROM @r; INSERT INTO @log (CaseName, Actual, Positive) VALUES (N'S5 Provincial of the whole congregation two', @u2, 1);

-- ===== 481: province delete =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = @p1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P1 delete a province with an active Provincial is refused', @v, -4);
PRINT '--- L1 provinces of congregation one: ZZ QA480 Province, InUse 1 (active Provincial)';
EXEC dbo.usp_CongregationProvince_Manage @ActionId = 5, @CongregationId = @c1;

-- ===== 480: type lock and congregation delete =====
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c2, @CongregationType = 2, @Name = N'ZZ QA480 Society Two', @CanonicalRight = 1, @InstituteForm = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C1 type change of a congregation with a portal account (no presence) is refused', @v, -96);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c2, @CongregationType = 1, @Name = N'ZZ QA480 Society Two', @Abbreviation = N'ZZ2', @CanonicalRight = 1, @InstituteForm = 1, @IsClerical = 0, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C2 update without a type change is allowed', @v, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @c2, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C3 delete a congregation with an active portal account (no province, no presence) is refused', @v, -4);
PRINT '--- L2 master list, search ZZ QA480: Society One InUse 1, Society Two InUse 1';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @Search = N'ZZ QA480';

-- Deactivate both accounts: the deletes go through, the type stays locked (the accounts keep their role).
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 3, @CongregationId = @c1, @Id = @u1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S6 deactivate the Provincial of the province', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationUser_Manage @ActionId = 3, @CongregationId = @c2, @Id = @u2, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'S7 deactivate the Provincial of congregation two', @v, 1);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_Congregation_Manage @ActionId = 2, @Id = @c2, @CongregationType = 2, @Name = N'ZZ QA480 Society Two', @CanonicalRight = 1, @InstituteForm = 1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C4 type change with an inactive portal account is still refused', @v, -96);
DELETE FROM @r; INSERT INTO @r EXEC dbo.usp_CongregationProvince_Manage @ActionId = 3, @Id = @p1, @UpdatedBy = 2;
SELECT @v = Result FROM @r; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'P2 delete a province whose Provincial is inactive', @v, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @c2, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C5 delete a congregation whose only portal account is inactive', @v, 1);
DELETE FROM @d2; INSERT INTO @d2 EXEC dbo.usp_Congregation_Manage @ActionId = 3, @Id = @c1, @UpdatedBy = 2;
SELECT @v = Result FROM @d2; INSERT INTO @log (CaseName, Actual, Expected) VALUES (N'C6 delete congregation one once its province is deleted and its account inactive', @v, 1);

PRINT '--- Assertions';
SELECT No, CaseName, Actual, CASE WHEN Positive = 1 THEN N'> 0' ELSE CAST(Expected AS nvarchar(20)) END AS Expected,
       CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN N'Pass' ELSE N'FAIL' END AS Outcome
FROM @log ORDER BY No;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN (Positive = 1 AND Actual > 0) OR (Positive = 0 AND Actual = Expected) THEN 1 ELSE 0 END) AS Passed FROM @log;

ROLLBACK TRANSACTION;
GO

SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ QA480%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.qa480.%') AS LeftoverAccounts;
GO

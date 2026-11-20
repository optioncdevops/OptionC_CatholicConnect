-- Check of script 043 (dbo.UserDetails.LastAppId / LastAppSignedInAt and dbo.usp_UserLastApp_Manage) in optionccom_ed. Everything runs inside a transaction that is
-- rolled back at the end, so no row stays. Run after 043: sqlcmd -C -I -b -d optionccom_ed -i db-test-user-last-app.sql
-- Every check prints PASS or FAIL; the script ends with the number of FAILs (must be 0).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Fails int = 0, @UserId int = (SELECT TOP (1) UserId FROM dbo.UserDetails WHERE IsDeleted = 0 OR IsDeleted IS NULL ORDER BY UserId);
DECLARE @Last TABLE (LastAppId int);
DECLARE @Rows TABLE (RowsAffected int);

IF COL_LENGTH(N'dbo.UserDetails', N'LastAppId') IS NOT NULL AND COL_LENGTH(N'dbo.UserDetails', N'LastAppSignedInAt') IS NOT NULL PRINT 'PASS columns exist';
ELSE BEGIN PRINT 'FAIL columns exist'; SET @Fails += 1; END

-- start from "never recorded"
UPDATE dbo.UserDetails SET LastAppId = NULL, LastAppSignedInAt = NULL WHERE UserId = @UserId;

INSERT INTO @Last EXEC dbo.usp_UserLastApp_Manage @ActionId = 1, @UserId = @UserId;
IF EXISTS (SELECT 1 FROM @Last WHERE LastAppId = 0) PRINT 'PASS 1 never recorded -> 0'; ELSE BEGIN PRINT 'FAIL 1 never recorded -> 0'; SET @Fails += 1; END
DELETE FROM @Last;

INSERT INTO @Rows EXEC dbo.usp_UserLastApp_Manage @ActionId = 2, @UserId = @UserId, @AppId = 2;
IF EXISTS (SELECT 1 FROM @Rows WHERE RowsAffected = 1) PRINT 'PASS 2 record Donor -> 1 row'; ELSE BEGIN PRINT 'FAIL 2 record Donor -> 1 row'; SET @Fails += 1; END
DELETE FROM @Rows;

INSERT INTO @Last EXEC dbo.usp_UserLastApp_Manage @ActionId = 1, @UserId = @UserId;
IF EXISTS (SELECT 1 FROM @Last WHERE LastAppId = 2) AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @UserId AND LastAppSignedInAt IS NOT NULL) PRINT 'PASS 1 after Donor -> 2 and the time is set';
ELSE BEGIN PRINT 'FAIL 1 after Donor -> 2 and the time is set'; SET @Fails += 1; END
DELETE FROM @Last;

INSERT INTO @Rows EXEC dbo.usp_UserLastApp_Manage @ActionId = 2, @UserId = @UserId, @AppId = 1;
INSERT INTO @Last EXEC dbo.usp_UserLastApp_Manage @ActionId = 1, @UserId = @UserId;
IF EXISTS (SELECT 1 FROM @Last WHERE LastAppId = 1) PRINT 'PASS 2 record Event -> 1'; ELSE BEGIN PRINT 'FAIL 2 record Event -> 1'; SET @Fails += 1; END
DELETE FROM @Last; DELETE FROM @Rows;

-- an app other than 1 or 2 changes nothing
INSERT INTO @Rows EXEC dbo.usp_UserLastApp_Manage @ActionId = 2, @UserId = @UserId, @AppId = 9;
INSERT INTO @Last EXEC dbo.usp_UserLastApp_Manage @ActionId = 1, @UserId = @UserId;
IF EXISTS (SELECT 1 FROM @Rows WHERE RowsAffected = 0) AND EXISTS (SELECT 1 FROM @Last WHERE LastAppId = 1) PRINT 'PASS 2 unknown app -> 0 rows, value kept';
ELSE BEGIN PRINT 'FAIL 2 unknown app -> 0 rows, value kept'; SET @Fails += 1; END
DELETE FROM @Last; DELETE FROM @Rows;

-- an unknown account answers 0 and changes nothing
INSERT INTO @Last EXEC dbo.usp_UserLastApp_Manage @ActionId = 1, @UserId = -12345;
IF EXISTS (SELECT 1 FROM @Last WHERE LastAppId = 0) PRINT 'PASS 1 unknown account -> 0'; ELSE BEGIN PRINT 'FAIL 1 unknown account -> 0'; SET @Fails += 1; END

-- an unknown ActionId ends in THROW
BEGIN TRY
    EXEC dbo.usp_UserLastApp_Manage @ActionId = 99;
    PRINT 'FAIL unknown ActionId did not throw'; SET @Fails += 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 PRINT 'PASS unknown ActionId -> THROW 50001'; ELSE BEGIN PRINT 'FAIL unknown ActionId threw ' + CAST(ERROR_NUMBER() AS varchar(20)); SET @Fails += 1; END
END CATCH

ROLLBACK TRANSACTION;
PRINT 'FAILS: ' + CAST(@Fails AS varchar(10));

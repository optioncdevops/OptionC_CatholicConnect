-- Database test of script 154 (owner correction 2026-11-20 of decision O15): the legacy link of dbo.Diocese is set only by SQL, ParishAcutis.usp_Diocese_Manage
-- version 5 neither takes nor writes nor returns it, and an Acutis update (ActionId 2) of a linked diocese keeps LegacyDioceseId / LegacyUserId. Also re-checks what
-- script 152 keeps (CK_Diocese_LegacyLink, UX_Diocese_LegacyDioceseId, Diocese.usp_LegacyLink_Get). Replaces db-test-152-legacy-link.sql, which called version 4 with
-- @LegacyDioceseId / @LegacyUserId and cannot run once 154 is applied. Fictional dioceses ("ZZ Link ...", accounts @zzl.local) and fictional legacy ids (900001 ...).
-- ParishAcutis.usp_Diocese_Manage opens and rolls back its own transaction, so it can run neither inside an outer test transaction (its ROLLBACK would end it) nor in an
-- INSERT ... EXEC of actions 1 to 3 (error 3915). Those actions therefore run directly (their one-row results are printed, each after a PRINT naming the expected Result)
-- and every case is checked on the table rows; a guarded cleanup at the start and at the end removes the fictional rows (the counts are printed last).
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-154-no-legacy-link.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

CREATE PROCEDURE #Cleanup
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @d TABLE (Id int PRIMARY KEY);
    INSERT INTO @d SELECT Id FROM dbo.Diocese WHERE Name LIKE N'ZZ Link Diocese%';
    BEGIN TRANSACTION;
    IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE DioceseId IN (SELECT Id FROM @d) AND Email NOT LIKE N'%@zzl.local')
        THROW 50001, 'Guard: a test diocese has an account that is not a test account; nothing was removed.', 1;
    UPDATE dbo.Diocese SET AdminUserId = NULL WHERE Id IN (SELECT Id FROM @d);
    DELETE FROM Diocese.ModuleRight WHERE DioceseId IN (SELECT Id FROM @d);
    DELETE FROM Diocese.DioceseSetting WHERE DioceseId IN (SELECT Id FROM @d);
    DELETE FROM dbo.UserDetails WHERE Email LIKE N'%@zzl.local' AND DioceseId IN (SELECT Id FROM @d);
    DELETE FROM dbo.Diocese WHERE Id IN (SELECT Id FROM @d);
    COMMIT TRANSACTION;
END
GO

EXEC #Cleanup;
CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #l (LegacyDioceseId int, LegacyUserId int);
GO

DECLARE @country int, @a int, @b int, @c int, @t nvarchar(200), @pw nvarchar(40), @admin int;
SET @pw = CONCAT(N'Aa1!', LEFT(REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N''), 16));
SELECT TOP (1) @country = c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id;
SELECT TOP (1) @admin = Id FROM dbo.UserDetails WHERE IsDeleted = 0 ORDER BY Id;

-- ===== the procedure no longer knows the link =====
SET @t = CAST((SELECT COUNT(1) FROM sys.parameters WHERE object_id = OBJECT_ID(N'ParishAcutis.usp_Diocese_Manage') AND name IN (N'@LegacyDioceseId', N'@LegacyUserId')) AS nvarchar(20));
INSERT #r (CaseName, Expected, Actual) VALUES (N'usp_Diocese_Manage has no @LegacyDioceseId / @LegacyUserId parameter', N'0', @t);
SET @t = CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'ParishAcutis.usp_Diocese_Manage')) LIKE N'%Legacy%' THEN N'mentions Legacy' ELSE N'no Legacy column' END;
INSERT #r (CaseName, Expected, Actual) VALUES (N'usp_Diocese_Manage names no legacy column (no -9 check, no CATCH mapping)', N'no Legacy column', @t);
SET @t = CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'ParishAcutis.usp_Diocese_Manage')) LIKE N'%-9 AS Result%' THEN N'has -9' ELSE N'no -9' END;
INSERT #r (CaseName, Expected, Actual) VALUES (N'usp_Diocese_Manage has no -9 result', N'no -9', @t);

-- ===== 1 insert: not linked =====
PRINT N'--- 1 insert A: expected Result > 0';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL1', @Name = N'ZZ Link Diocese A', @CountryId = @country, @AdminEmail = N'a@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'A', @AdminGender = 0, @Password = @pw, @CreatedBy = @admin;
SELECT @a = Id, @t = CONCAT(ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL'), N'/', ISNULL(CAST(LegacyUserId AS nvarchar(20)), N'NULL')) FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese A' AND IsDeleted = 0;
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 insert stores no link (NULL/NULL)', N'NULL/NULL', @t);

PRINT N'--- 1 insert B: expected Result > 0';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL2', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @Password = @pw, @CreatedBy = @admin;
SELECT @b = Id FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese B' AND IsDeleted = 0;

-- ===== the administrator links A by SQL =====
UPDATE dbo.Diocese SET LegacyDioceseId = 900001, LegacyUserId = 900 WHERE Id = @a;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SELECT @t = CONCAT(COUNT(1), N':', MAX(LegacyDioceseId), N'/', MAX(LegacyUserId)) FROM #l;
INSERT #r (CaseName, Expected, Actual) VALUES (N'SQL link, then LegacyLink_Get of the linked diocese: one row', N'1:900001/900', @t);

-- ===== 2 update of the linked diocese keeps the link (critical) =====
PRINT N'--- 2 update A (other motto, city, administrator name): expected Result 1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @a, @Code = N'ZZL1', @Name = N'ZZ Link Diocese A', @Motto = N'Kept', @City = N'Link City', @CountryId = @country,
    @AdminEmail = N'a@zzl.local', @AdminFirstName = N'Linked', @AdminLastName = N'A', @AdminGender = 0, @UpdatedBy = @admin;
SELECT @t = CONCAT(Motto, N'|', City, N'|', LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Id = @a;
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 Acutis update of a linked diocese saves the form and keeps LegacyDioceseId/LegacyUserId', N'Kept|Link City|900001/900', @t);
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'2 after the update LegacyLink_Get still finds the link', N'1', @t);

PRINT N'--- 2 update A with a new logo name and then removing it: expected Result 1 twice';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @a, @Code = N'ZZL1', @Name = N'ZZ Link Diocese A', @CountryId = @country, @LogoFileName = N'zzl-logo.png',
    @AdminEmail = N'a@zzl.local', @AdminFirstName = N'Linked', @AdminLastName = N'A', @AdminGender = 0, @UpdatedBy = @admin;
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @a, @Code = N'ZZL1', @Name = N'ZZ Link Diocese A', @CountryId = @country, @RemoveLogo = 1,
    @AdminEmail = N'a@zzl.local', @AdminFirstName = N'Linked', @AdminLastName = N'A', @AdminGender = 0, @UpdatedBy = @admin;
SELECT @t = CONCAT(ISNULL(LogoFileName, N'no logo'), N'|', LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Id = @a;
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 logo saves keep the link too', N'no logo|900001/900', @t);

PRINT N'--- 2 update B with the code of A: expected Result -1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @b, @Code = N'ZZL1', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @UpdatedBy = @admin;
SELECT @t = Code FROM dbo.Diocese WHERE Id = @b;
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 the other results are unchanged (-1 code used: B keeps its code)', N'ZZL2', @t);

-- ===== 4 get by id no longer returns the link (23 columns) =====
CREATE TABLE #g (Id int, Code nvarchar(20), Name nvarchar(250), Motto nvarchar(50), StartedOn date, EstablishedOn date, AddressLine1 nvarchar(255), AddressLine2 nvarchar(255),
    City nvarchar(50), StateId int, ZipCode nvarchar(10), CountryId int, Email nvarchar(255), Mobile nvarchar(20), Phone nvarchar(20), Fax nvarchar(15), Website nvarchar(255),
    IsClosed bit, HasLogo bit, AdminEmail nvarchar(255), AdminFirstName nvarchar(100), AdminLastName nvarchar(100), AdminGender tinyint);
BEGIN TRY
    INSERT #g EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 4, @Id = @a;
    SELECT @t = CONCAT(COUNT(1), N':', MAX(Code), N'/', MAX(AdminFirstName)) FROM #g;
END TRY
BEGIN CATCH
    SET @t = CONCAT(N'error ', ERROR_NUMBER());
END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'4 get by id returns the 23 columns without the link', N'1:ZZL1/Linked', @t);

-- ===== what script 152 keeps =====
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = 2147483000;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of an unknown diocese: no row', N'0', @t);
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @b;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of a diocese that is not linked: no row', N'0', @t);
UPDATE dbo.Diocese SET IsClosed = 1 WHERE Id = @a;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of a closed diocese: no row', N'0', @t);
UPDATE dbo.Diocese SET IsClosed = 0 WHERE Id = @a;

BEGIN TRY UPDATE dbo.Diocese SET LegacyUserId = NULL WHERE Id = @a; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: a legacy diocese without a legacy user is refused', N'547', @t);
BEGIN TRY UPDATE dbo.Diocese SET LegacyDioceseId = 0, LegacyUserId = 0 WHERE Id = @a; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: zero ids are refused', N'547', @t);
BEGIN TRY UPDATE dbo.Diocese SET LegacyDioceseId = 900001, LegacyUserId = 1 WHERE Id = @b; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'UX: a second live diocese with the same legacy diocese is refused', N'2601', @t);

SET @t = CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Diocese.usp_Diocese_UpdateProfile')) LIKE N'%Legacy%' THEN N'mentions Legacy' ELSE N'no Legacy column' END;
INSERT #r (CaseName, Expected, Actual) VALUES (N'Diocese.usp_Diocese_UpdateProfile names no legacy column', N'no Legacy column', @t);

-- ===== unlink by SQL; 3 delete frees the legacy diocese =====
UPDATE dbo.Diocese SET LegacyDioceseId = 900002, LegacyUserId = 902 WHERE Id = @b;
UPDATE dbo.Diocese SET LegacyDioceseId = NULL, LegacyUserId = NULL WHERE Id = @b;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @b;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SQL unlink (NULL, NULL): LegacyLink_Get finds no row', N'0', @t);

PRINT N'--- 3 delete A: expected Result 1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 3, @Id = @a, @UpdatedBy = @admin;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of a deleted diocese: no row', N'0', @t);
PRINT N'--- 1 insert C: expected Result > 0';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL3', @Name = N'ZZ Link Diocese C', @CountryId = @country, @AdminEmail = N'c@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'C', @AdminGender = 0, @Password = @pw, @CreatedBy = @admin;
SELECT @c = Id FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese C' AND IsDeleted = 0;
BEGIN TRY UPDATE dbo.Diocese SET LegacyDioceseId = 900001, LegacyUserId = 903 WHERE Id = @c; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'the legacy diocese of a deleted diocese can be linked again by SQL', N'no error', @t);

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed FROM #r;
GO

EXEC #Cleanup;
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ Link%') AS LeftDioceses, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zzl.local') AS LeftUsers;
GO

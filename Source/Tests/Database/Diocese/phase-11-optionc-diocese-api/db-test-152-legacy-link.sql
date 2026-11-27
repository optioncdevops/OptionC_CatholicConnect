-- SUPERSEDED (2026-11-20): kept as the record of script 152 (18 / 18 on 2026-11-19). Script 154 removed @LegacyDioceseId / @LegacyUserId from
-- ParishAcutis.usp_Diocese_Manage (owner correction: the link is set only by SQL), so this file no longer runs; use db-test-154-no-legacy-link.sql.
-- Database test of script 152 (owner decision O15): the legacy link columns of dbo.Diocese, CK_Diocese_LegacyLink, UX_Diocese_LegacyDioceseId, the link in
-- ParishAcutis.usp_Diocese_Manage (actions 1, 2, 3, 4 and the result -9) and Diocese.usp_LegacyLink_Get, with fictional dioceses ("ZZ Link ...", accounts @zzl.local) and
-- fictional legacy ids (900001 ...).
-- ParishAcutis.usp_Diocese_Manage opens and rolls back its own transaction, so it can run neither inside an outer test transaction (its ROLLBACK would end it) nor in an
-- INSERT ... EXEC (error 3915). Its actions therefore run directly (their one-row results are printed, each after a PRINT naming the expected Result) and every case is
-- checked on the table rows; a guarded cleanup at the start and at the end removes the fictional rows (the counts are printed last).
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-152-legacy-link.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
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

-- ===== 1 insert =====
PRINT N'--- 1 insert A with a link: expected Result > 0';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL1', @Name = N'ZZ Link Diocese A', @CountryId = @country, @AdminEmail = N'a@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'A', @AdminGender = 0, @Password = @pw, @LegacyDioceseId = 900001, @LegacyUserId = 900, @CreatedBy = @admin;
SELECT @a = Id, @t = CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese A' AND IsDeleted = 0;
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 insert with a link stores the link', N'900001/900', @t);

PRINT N'--- 1 insert B with the legacy diocese of A: expected Result -9';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL2', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @Password = @pw, @LegacyDioceseId = 900001, @LegacyUserId = 901, @CreatedBy = @admin;
SET @t = CONCAT((SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese B'), N'/', (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email = N'b@zzl.local'));
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 the insert with a used legacy diocese wrote no diocese and no account', N'0/0', @t);

PRINT N'--- 1 insert B without a link: expected Result > 0';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL2', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @Password = @pw, @CreatedBy = @admin;
SELECT @b = Id, @t = CONCAT(ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL'), N'/', ISNULL(CAST(LegacyUserId AS nvarchar(20)), N'NULL')) FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese B' AND IsDeleted = 0;
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 insert without a link stores NULL/NULL', N'NULL/NULL', @t);

-- ===== 2 update =====
PRINT N'--- 2 update B with the legacy diocese of A: expected Result -9';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @b, @Code = N'ZZL2', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @LegacyDioceseId = 900001, @LegacyUserId = 901, @UpdatedBy = @admin;
SELECT @t = CONCAT(ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL'), N'/', ISNULL(CAST(LegacyUserId AS nvarchar(20)), N'NULL')) FROM dbo.Diocese WHERE Id = @b;
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 the update of B with a used legacy diocese left B unlinked', N'NULL/NULL', @t);

PRINT N'--- 2 update A keeping its own legacy diocese, another legacy user: expected Result 1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @a, @Code = N'ZZL1', @Name = N'ZZ Link Diocese A', @CountryId = @country, @AdminEmail = N'a@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'A', @AdminGender = 0, @LegacyDioceseId = 900001, @LegacyUserId = 905, @UpdatedBy = @admin;
SELECT @t = CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Id = @a;
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 update of A keeps its own legacy diocese and changes the user', N'900001/905', @t);

PRINT N'--- 2 update B with a free legacy diocese: expected Result 1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @b, @Code = N'ZZL2', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @LegacyDioceseId = 900002, @LegacyUserId = 902, @UpdatedBy = @admin;
SELECT @t = CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Id = @b;
INSERT #r (CaseName, Expected, Actual) VALUES (N'2 update of B with a free legacy diocese links it', N'900002/902', @t);

-- ===== 4 get by id =====
CREATE TABLE #g (Id int, Code nvarchar(20), Name nvarchar(250), Motto nvarchar(50), StartedOn date, EstablishedOn date, AddressLine1 nvarchar(255), AddressLine2 nvarchar(255),
    City nvarchar(50), StateId int, ZipCode nvarchar(10), CountryId int, Email nvarchar(255), Mobile nvarchar(20), Phone nvarchar(20), Fax nvarchar(15), Website nvarchar(255),
    IsClosed bit, HasLogo bit, AdminEmail nvarchar(255), AdminFirstName nvarchar(100), AdminLastName nvarchar(100), AdminGender tinyint, LegacyDioceseId int, LegacyUserId int);
INSERT #g EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 4, @Id = @a;
SELECT @t = CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM #g;
INSERT #r (CaseName, Expected, Actual) VALUES (N'4 get by id returns the link', N'900001/905', @t);

-- ===== Diocese.usp_LegacyLink_Get =====
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SELECT @t = CONCAT(COUNT(1), N':', MAX(LegacyDioceseId), N'/', MAX(LegacyUserId)) FROM #l;
INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of a linked diocese: one row', N'1:900001/905', @t);
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = 2147483000;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of an unknown diocese: no row', N'0', @t);
UPDATE dbo.Diocese SET IsClosed = 1 WHERE Id = @a;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of a closed diocese: no row', N'0', @t);
UPDATE dbo.Diocese SET IsClosed = 0 WHERE Id = @a;

-- ===== CK_Diocese_LegacyLink and UX_Diocese_LegacyDioceseId =====
BEGIN TRY UPDATE dbo.Diocese SET LegacyUserId = NULL WHERE Id = @a; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: a legacy diocese without a legacy user is refused', N'547', @t);
BEGIN TRY UPDATE dbo.Diocese SET LegacyDioceseId = NULL WHERE Id = @a; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: a legacy user without a legacy diocese is refused', N'547', @t);
BEGIN TRY UPDATE dbo.Diocese SET LegacyDioceseId = 0, LegacyUserId = 0 WHERE Id = @a; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: zero ids are refused', N'547', @t);
BEGIN TRY UPDATE dbo.Diocese SET LegacyDioceseId = 900001, LegacyUserId = 1 WHERE Id = @b; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'UX: a second live diocese with the same legacy diocese is refused', N'2601', @t);

-- ===== the Diocese portal's own profile save does not touch the link =====
SET @t = CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Diocese.usp_Diocese_UpdateProfile')) LIKE N'%Legacy%' THEN N'mentions Legacy' ELSE N'no Legacy column' END;
INSERT #r (CaseName, Expected, Actual) VALUES (N'Diocese.usp_Diocese_UpdateProfile names no legacy column', N'no Legacy column', @t);

-- ===== 2 update without a link removes it; 3 delete frees the legacy diocese =====
PRINT N'--- 2 update B without a link: expected Result 1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @b, @Code = N'ZZL2', @Name = N'ZZ Link Diocese B', @CountryId = @country, @AdminEmail = N'b@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'B', @AdminGender = 1, @UpdatedBy = @admin;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @b;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'2 update without a link removes it (LegacyLink_Get: no row)', N'0', @t);

PRINT N'--- 3 delete A: expected Result 1';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 3, @Id = @a, @UpdatedBy = @admin;
DELETE #l; INSERT #l EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a;
SET @t = CAST((SELECT COUNT(1) FROM #l) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of a deleted diocese: no row', N'0', @t);
PRINT N'--- 1 insert C with the legacy diocese of the deleted A: expected Result > 0';
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = N'ZZL3', @Name = N'ZZ Link Diocese C', @CountryId = @country, @AdminEmail = N'c@zzl.local',
    @AdminFirstName = N'Link', @AdminLastName = N'C', @AdminGender = 0, @Password = @pw, @LegacyDioceseId = 900001, @LegacyUserId = 903, @CreatedBy = @admin;
SELECT @c = Id, @t = CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Name = N'ZZ Link Diocese C' AND IsDeleted = 0;
INSERT #r (CaseName, Expected, Actual) VALUES (N'1 the legacy diocese of a deleted diocese can be linked again', N'900001/903', @t);

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed FROM #r;
GO

EXEC #Cleanup;
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ Link%') AS LeftDioceses, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zzl.local') AS LeftUsers;
GO

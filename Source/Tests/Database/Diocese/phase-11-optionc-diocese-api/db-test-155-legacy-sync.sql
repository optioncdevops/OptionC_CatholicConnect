-- Database test of script 155 (owner decision O16, 2026-11-20): dbo.Parish.LegacyParishId with CK_Parish_LegacyParishId, UX_Parish_LegacyParishId and
-- IX_Parish_LegacyPending, and the five dbo.usp_LegacySync_* procedures the ParishAcutis and Diocese APIs use to read what the legacy diocese / parish is
-- created from and to store the legacy ids. Fictional rows only ("ZZ Sync ..." dioceses and parishes, account @zzs.local, legacy ids 910001 ... and
-- negative parish ids), all inside one transaction that is rolled back at the end (none of these procedures opens a transaction of its own), so nothing stays.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-155-legacy-sync.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #link (LinkResult int);
CREATE TABLE #dio (Id int, Name nvarchar(250), AddressLine1 nvarchar(255), City nvarchar(50), StateCode nvarchar(4), StateName nvarchar(60), ZipCode nvarchar(10),
    CountryName nvarchar(60), Phone nvarchar(20), Fax nvarchar(15), Website nvarchar(255), AdminFirstName nvarchar(100), AdminLastName nvarchar(100), AdminEmail nvarchar(255),
    LegacyDioceseId int, LegacyUserId int, IsDeleted bit);
CREATE TABLE #par (Id int, DioceseId int, MainParishId int, Code nvarchar(20), Name nvarchar(250), AddressLine1 nvarchar(255), City nvarchar(100), StateCode nvarchar(4),
    ZipCode nvarchar(10), Phone nvarchar(20), Email nvarchar(255), Website nvarchar(255), IsDeleted bit, LegacyParishId int, LegacyDioceseId int);
CREATE TABLE #pending (Id int);

BEGIN TRANSACTION;

DECLARE @state int, @country int, @a int, @b int, @admin int, @p1 int, @p2 int, @p3 int, @m1 int, @t nvarchar(200);
SELECT TOP (1) @state = s.Id, @country = s.CountryId FROM dbo.State AS s WHERE s.IsActive = 1 AND s.Code IS NOT NULL ORDER BY s.Id;

-- ===== objects of the script =====
SET @t = CONCAT(COL_LENGTH(N'dbo.Parish', N'LegacyParishId'), N'/', (SELECT COUNT(1) FROM sys.check_constraints WHERE name = N'CK_Parish_LegacyParishId'), N'/',
    (SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'UX_Parish_LegacyParishId' AND is_unique = 1 AND has_filter = 1), N'/',
    (SELECT COUNT(1) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'IX_Parish_LegacyPending' AND has_filter = 1));
INSERT #r (CaseName, Expected, Actual) VALUES (N'column int, check, unique filtered index, pending filtered index exist', N'4/1/1/1', @t);
SET @t = CAST((SELECT COUNT(1) FROM sys.procedures WHERE SCHEMA_NAME(schema_id) = N'dbo' AND name IN (N'usp_LegacySync_GetDiocese', N'usp_LegacySync_GetParish',
    N'usp_LegacySync_GetPendingParishes', N'usp_LegacySync_SetDioceseLink', N'usp_LegacySync_SetParishLink')) AS nvarchar(20));
INSERT #r (CaseName, Expected, Actual) VALUES (N'the five dbo.usp_LegacySync_* procedures exist', N'5', @t);

-- ===== fictional rows =====
INSERT INTO dbo.Diocese (Name, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Phone, Website) VALUES (N'ZZ Sync Diocese A', N'1 Square', N'Town', @state, N'11111', @country, N'5550001', N'', N'https://zzs.local');
SET @a = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked) VALUES (@a, N'admin@zzs.local', 0x01, N'Zed', N'Sync', 1, 1, 0);
SET @admin = SCOPE_IDENTITY();
UPDATE dbo.Diocese SET AdminUserId = @admin WHERE Id = @a;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ Sync Diocese B', @country);
SET @b = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Landline, Email)
VALUES (@a, N'ZZS1', N'ZZ Sync Parish 1', N'P', '2000-01-01', '2000-01-01', N'2 Road', N'Town', @state, N'22222', @country, N'5550002', NULL, N'p1@zzs.local');
SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Landline, Email)
VALUES (@a, N'ZZS2', N'ZZ Sync Parish 2', N'P', '2000-01-01', '2000-01-01', N'3 Road', N'Town', @state, N'22222', @country, N'5550003', N'5550004', N'p2@zzs.local');
SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@b, N'ZZS3', N'ZZ Sync Parish 3', N'P', '2000-01-01', '2000-01-01', N'4 Road', N'Town', @state, N'22222', @country, N'5550005', N'p3@zzs.local');
SET @p3 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@a, @p1, N'ZZSM', N'ZZ Sync Mission', N'P', '2000-01-01', '2000-01-01', N'5 Road', N'Town', @state, N'22222', @country, N'5550006', N'm1@zzs.local');
SET @m1 = SCOPE_IDENTITY();

-- ===== GetDiocese =====
INSERT #dio EXEC dbo.usp_LegacySync_GetDiocese @DioceseId = @a;
SELECT @t = CONCAT(Name, N'|', City, N'|', CASE WHEN StateCode IS NULL THEN N'no state' ELSE N'state' END, N'|', CASE WHEN CountryName IS NULL THEN N'no country' ELSE N'country' END, N'|', Phone, N'|', AdminFirstName, N' ', AdminLastName, N'|', AdminEmail, N'|', ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL'), N'|', IsDeleted) FROM #dio;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetDiocese: values, state and country, the mobile when Phone is empty, the administrator, no link', N'ZZ Sync Diocese A|Town|state|country|5550001|Zed Sync|admin@zzs.local|NULL|0', @t);
SET @t = CASE WHEN EXISTS (SELECT 1 FROM tempdb.sys.columns WHERE object_id = OBJECT_ID(N'tempdb..#dio') AND name LIKE N'%Password%') THEN N'has password' ELSE N'no password' END;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetDiocese returns no password column (the INSERT EXEC shape matched without one)', N'no password', @t);
DELETE #dio; INSERT #dio EXEC dbo.usp_LegacySync_GetDiocese @DioceseId = -1;
SET @t = CAST((SELECT COUNT(1) FROM #dio) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'GetDiocese of an unknown id: no row', N'0', @t);

-- ===== SetDioceseLink =====
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @a, @LegacyDioceseId = 910001, @LegacyUserId = 911;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Id = @a));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink stores the link of a live, unlinked diocese', N'1 910001/911', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @a, @LegacyDioceseId = 910002, @LegacyUserId = 912;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT CONCAT(LegacyDioceseId, N'/', LegacyUserId) FROM dbo.Diocese WHERE Id = @a));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink never overwrites an existing link', N'0 910001/911', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @b, @LegacyDioceseId = 910001, @LegacyUserId = 913;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL') FROM dbo.Diocese WHERE Id = @b));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink refuses a legacy diocese another live diocese has', N'-1 NULL', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = -1, @LegacyDioceseId = 910003, @LegacyUserId = 914;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink of an unknown diocese', N'0', @t);

-- ===== GetPendingParishes =====
INSERT #pending EXEC dbo.usp_LegacySync_GetPendingParishes @DioceseId = @a, @MaxRows = 100;
SET @t = CONCAT((SELECT COUNT(1) FROM #pending), N' ', CASE WHEN EXISTS (SELECT 1 FROM #pending WHERE Id = @m1) THEN N'mission listed' ELSE N'no mission' END);
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetPendingParishes: the two live main parishes of A, not the mission parish', N'2 no mission', @t);
DELETE #pending; INSERT #pending EXEC dbo.usp_LegacySync_GetPendingParishes @DioceseId = @a, @MaxRows = 1;
SET @t = CONCAT((SELECT COUNT(1) FROM #pending), N' ', CASE WHEN (SELECT MIN(Id) FROM #pending) = @p1 THEN N'oldest first' ELSE N'other' END);
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetPendingParishes keeps to @MaxRows, oldest first', N'1 oldest first', @t);

-- ===== GetParish and SetParishLink =====
INSERT #par EXEC dbo.usp_LegacySync_GetParish @ParishId = @p2;
SELECT @t = CONCAT(Code, N'|', Name, N'|', Phone, N'|', CASE WHEN StateCode IS NULL THEN N'no state' ELSE N'state' END, N'|', ISNULL(CAST(MainParishId AS nvarchar(20)), N'NULL'), N'|', ISNULL(CAST(LegacyParishId AS nvarchar(20)), N'NULL'), N'|', LegacyDioceseId) FROM #par;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetParish: values, the landline before the mobile, its diocese''s legacy id', N'ZZS2|ZZ Sync Parish 2|5550004|state|NULL|NULL|910001', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p1, @LegacyParishId = -910001;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT LegacyParishId FROM dbo.Parish WHERE Id = @p1));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink stores a negative legacy parish id', N'1 -910001', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p1, @LegacyParishId = -910009;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT LegacyParishId FROM dbo.Parish WHERE Id = @p1));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink never overwrites an existing link', N'0 -910001', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p3, @LegacyParishId = -910001;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink refuses a legacy parish another live parish has', N'-1', @t);
DELETE #pending; INSERT #pending EXEC dbo.usp_LegacySync_GetPendingParishes @DioceseId = @a, @MaxRows = 100;
SET @t = CONCAT((SELECT COUNT(1) FROM #pending), N' ', (SELECT MIN(Id) FROM #pending) - @p2);
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetPendingParishes no longer lists a linked parish', N'1 0', @t);
BEGIN TRY UPDATE dbo.Parish SET LegacyParishId = 0 WHERE Id = @p3; SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: a legacy parish id of 0 is refused', N'547', @t);

-- ===== a deleted parish frees its legacy parish; a deleted parish is not linked again =====
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @p1;
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p3, @LegacyParishId = -910001;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'the legacy parish of a deleted parish can be linked to another parish', N'1', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @m1, @LegacyParishId = -910005;
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @p2;
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p2, @LegacyParishId = -910006;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink of a deleted parish stores nothing', N'0', @t);
DELETE #par; INSERT #par EXEC dbo.usp_LegacySync_GetParish @ParishId = @p1;
SELECT @t = CONCAT(IsDeleted, N' ', LegacyParishId) FROM #par;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetParish of a deleted parish still returns it with its legacy id (for the delete sync)', N'1 -910001', @t);
UPDATE dbo.Diocese SET IsDeleted = 1 WHERE Id = @a;
DELETE #dio; INSERT #dio EXEC dbo.usp_LegacySync_GetDiocese @DioceseId = @a;
SELECT @t = CONCAT(IsDeleted, N' ', LegacyDioceseId, N'/', LegacyUserId) FROM #dio;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetDiocese of a deleted diocese still returns its link (for the delete sync)', N'1 910001/911', @t);

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed FROM #r;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ Sync%') AS LeftDioceses, (SELECT COUNT(1) FROM dbo.Parish WHERE Code LIKE N'ZZS%') AS LeftParishes, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zzs.local') AS LeftUsers;

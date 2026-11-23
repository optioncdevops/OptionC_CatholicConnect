-- Database test of script 156 (owner decision O17, 2026-11-23), run against the versions of script 157 (O18: Diocese.usp_LegacyLink_Get without
-- HasRemovedUsers, dbo.usp_LegacySync_GetRemovedUsers over every diocese; the removed-login cases read only this test's logins 9200 to 9299): the cross-reference tables dbo.LegacyDioceseXref, dbo.LegacyParishXref and dbo.LegacyUserXref, the
-- old link columns gone, and every outcome of the nine procedures (dbo.usp_LegacySync_* and Diocese.usp_LegacyLink_Get). Fictional rows only ("ZZ Xref ..."
-- dioceses and parishes, accounts @zzx.local, legacy ids 920001 ... and negative parish ids), all inside one transaction that is rolled back at the end; the
-- procedures that open a transaction of their own never end the caller's on a refusal, which the @@TRANCOUNT cases prove.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-156-legacy-xref.sql      (prints Seq, CaseName, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(160), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #link (LinkResult int);
CREATE TABLE #rows (RowsAffected int);
CREATE TABLE #dio (Id int, Name nvarchar(250), AddressLine1 nvarchar(255), City nvarchar(50), StateCode nvarchar(4), StateName nvarchar(60), ZipCode nvarchar(10),
    CountryName nvarchar(60), Phone nvarchar(20), Fax nvarchar(15), Website nvarchar(255), AdminFirstName nvarchar(100), AdminLastName nvarchar(100), AdminEmail nvarchar(255),
    LegacyDioceseId int, IsClosed bit, IsDeleted bit);
CREATE TABLE #par (Id int, DioceseId int, MainParishId int, Code nvarchar(20), Name nvarchar(250), AddressLine1 nvarchar(255), City nvarchar(100), StateCode nvarchar(4),
    ZipCode nvarchar(10), Phone nvarchar(20), Email nvarchar(255), Website nvarchar(255), IsDeleted bit, LegacyParishId int, LegacyDioceseId int);
CREATE TABLE #pending (Id int);
CREATE TABLE #usr (Id int, DioceseId int, Email nvarchar(255), FirstName nvarchar(100), LastName nvarchar(100), IsUsable bit, LegacyDioceseId int, LinkedLegacyDioceseId int,
    LegacySiteLoginId int, IsDisabled bit);
CREATE TABLE #removed (UserId int, LegacyDioceseId int, LegacySiteLoginId int);
CREATE TABLE #guard (LegacyDioceseId int, LegacySiteLoginId int, UserSyncDue bit);

BEGIN TRANSACTION;

DECLARE @state int, @country int, @a int, @b int, @admin int, @u2 int, @u3 int, @p1 int, @p2 int, @p3 int, @m1 int, @t nvarchar(200);
SELECT TOP (1) @state = s.Id, @country = s.CountryId FROM dbo.State AS s WHERE s.IsActive = 1 AND s.Code IS NOT NULL ORDER BY s.Id;

-- ===== objects of the script =====
SET @t = CONCAT((SELECT COUNT(1) FROM sys.tables WHERE SCHEMA_NAME(schema_id) = N'dbo' AND name IN (N'LegacyDioceseXref', N'LegacyParishXref', N'LegacyUserXref')), N'/',
    ISNULL(COL_LENGTH(N'dbo.Diocese', N'LegacyDioceseId'), 0) + ISNULL(COL_LENGTH(N'dbo.Diocese', N'LegacyUserId'), 0) + ISNULL(COL_LENGTH(N'dbo.Parish', N'LegacyParishId'), 0), N'/',
    (SELECT COUNT(1) FROM sys.indexes WHERE name IN (N'UX_Diocese_LegacyDioceseId', N'UX_Parish_LegacyParishId', N'IX_Parish_LegacyPending')), N'/',
    (SELECT COUNT(1) FROM sys.check_constraints WHERE name IN (N'CK_Diocese_LegacyLink', N'CK_Parish_LegacyParishId')));
INSERT #r (CaseName, Expected, Actual) VALUES (N'three xref tables exist; the old columns, indexes and checks are gone', N'3/0/0/0', @t);
SET @t = CONCAT((SELECT COUNT(1) FROM sys.indexes WHERE name IN (N'UX_LegacyDioceseXref_LegacyDioceseId', N'UX_LegacyParishXref_LegacyParishId', N'UX_LegacyUserXref_LegacySiteLoginId') AND is_unique = 1), N'/',
    (SELECT COUNT(1) FROM sys.indexes WHERE name = N'IX_LegacyUserXref_LegacyDioceseId' AND has_filter = 1), N'/',
    (SELECT COUNT(1) FROM sys.foreign_keys WHERE name IN (N'FK_LegacyDioceseXref_Diocese', N'FK_LegacyParishXref_Parish', N'FK_LegacyUserXref_UserDetails') AND delete_referential_action = 1));
INSERT #r (CaseName, Expected, Actual) VALUES (N'three unique indexes, the filtered login index, three cascading foreign keys', N'3/1/3', @t);
SET @t = CAST((SELECT COUNT(1) FROM sys.procedures WHERE (SCHEMA_NAME(schema_id) = N'dbo' AND name IN (N'usp_LegacySync_GetDiocese', N'usp_LegacySync_GetParish', N'usp_LegacySync_GetPendingParishes',
    N'usp_LegacySync_SetDioceseLink', N'usp_LegacySync_SetParishLink', N'usp_LegacySync_GetUser', N'usp_LegacySync_SetUserLink', N'usp_LegacySync_GetRemovedUsers', N'usp_LegacySync_SetUserDisabled'))
    OR (SCHEMA_NAME(schema_id) = N'Diocese' AND name = N'usp_LegacyLink_Get')) AS nvarchar(20));
INSERT #r (CaseName, Expected, Actual) VALUES (N'the nine dbo.usp_LegacySync_* procedures and Diocese.usp_LegacyLink_Get exist', N'10', @t);

-- ===== fictional rows =====
INSERT INTO dbo.Diocese (Name, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Phone, Website) VALUES (N'ZZ Xref Diocese A', N'1 Square', N'Town', @state, N'11111', @country, N'5550001', N'', N'https://zzx.local');
SET @a = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES (@a, N'admin@zzx.local', 0x01, N'Zed', N'Xref', 1, 1, 0, 1);
SET @admin = SCOPE_IDENTITY();
UPDATE dbo.Diocese SET AdminUserId = @admin WHERE Id = @a;
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES (@a, N'bea@zzx.local', 0x01, N'Bea', N'Brown', 1, 1, 0, 1);
SET @u2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess) VALUES (@a, N'cal@zzx.local', 0x01, N'Cal', N'Cole', 1, 1, 0, 1);
SET @u3 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ Xref Diocese B', @country);
SET @b = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Landline, Email)
VALUES (@a, N'ZZX1', N'ZZ Xref Parish 1', N'P', '2000-01-01', '2000-01-01', N'2 Road', N'Town', @state, N'22222', @country, N'5550002', NULL, N'p1@zzx.local');
SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Landline, Email)
VALUES (@a, N'ZZX2', N'ZZ Xref Parish 2', N'P', '2000-01-01', '2000-01-01', N'3 Road', N'Town', @state, N'22222', @country, N'5550003', N'5550004', N'p2@zzx.local');
SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@b, N'ZZX3', N'ZZ Xref Parish 3', N'P', '2000-01-01', '2000-01-01', N'4 Road', N'Town', @state, N'22222', @country, N'5550005', N'p3@zzx.local');
SET @p3 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, StateId, ZipCode, CountryId, Mobile, Email)
VALUES (@a, @p1, N'ZZXM', N'ZZ Xref Mission', N'P', '2000-01-01', '2000-01-01', N'5 Road', N'Town', @state, N'22222', @country, N'5550006', N'm1@zzx.local');
SET @m1 = SCOPE_IDENTITY();

-- ===== GetDiocese and SetDioceseLink =====
INSERT #dio EXEC dbo.usp_LegacySync_GetDiocese @DioceseId = @a;
SELECT @t = CONCAT(Name, N'|', Phone, N'|', AdminEmail, N'|', ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL'), N'|', IsClosed, N'|', IsDeleted) FROM #dio;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetDiocese: values, the mobile when Phone is empty, the administrator, no link, closed flag', N'ZZ Xref Diocese A|5550001|admin@zzx.local|NULL|0|0', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @a, @LegacyDioceseId = 920001, @LegacySiteLoginId = 9201, @LegacyUserId = 9301;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT LegacyDioceseId FROM dbo.LegacyDioceseXref WHERE DioceseId = @a), N' ',
    (SELECT CONCAT(LegacyDioceseId, N'/', LegacySiteLoginId, N'/', LegacyUserId) FROM dbo.LegacyUserXref WHERE UserId = @admin));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink stores the diocese link and the administrator''s own login', N'1 920001 920001/9201/9301', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @a, @LegacyDioceseId = 920009, @LegacySiteLoginId = 9209;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT LegacyDioceseId FROM dbo.LegacyDioceseXref WHERE DioceseId = @a), N' ', @@TRANCOUNT);
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink never overwrites a link (and keeps the caller''s transaction)', N'0 920001 1', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @b, @LegacyDioceseId = 920001;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT COUNT(1) FROM dbo.LegacyDioceseXref WHERE DioceseId = @b), N' ', @@TRANCOUNT);
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink refuses a legacy diocese another diocese has (caller''s transaction kept)', N'-1 0 1', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = @b, @LegacyDioceseId = 920002, @LegacySiteLoginId = 9201;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT COUNT(1) FROM dbo.LegacyDioceseXref WHERE DioceseId = @b));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink refuses a legacy login another account has', N'-1 0', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetDioceseLink @DioceseId = -1, @LegacyDioceseId = 920003;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetDioceseLink of an unknown diocese', N'0', @t);
BEGIN TRY INSERT INTO dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId) VALUES (@b, 0); SET @t = N'no error'; END TRY BEGIN CATCH SET @t = CAST(ERROR_NUMBER() AS nvarchar(20)); END CATCH
INSERT #r (CaseName, Expected, Actual) VALUES (N'CK: a legacy diocese id of 0 is refused', N'547', @t);
DELETE #dio; INSERT #dio EXEC dbo.usp_LegacySync_GetDiocese @DioceseId = @a;
SET @t = CAST((SELECT LegacyDioceseId FROM #dio) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'GetDiocese returns the stored link', N'920001', @t);

-- ===== parishes =====
INSERT #pending EXEC dbo.usp_LegacySync_GetPendingParishes @DioceseId = @a, @MaxRows = 100;
SET @t = CONCAT((SELECT COUNT(1) FROM #pending), N' ', CASE WHEN EXISTS (SELECT 1 FROM #pending WHERE Id = @m1) THEN N'mission listed' ELSE N'no mission' END);
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetPendingParishes: the two live main parishes of A, not the mission parish', N'2 no mission', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p1, @LegacyParishId = -920001;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT LegacyParishId FROM dbo.LegacyParishXref WHERE ParishId = @p1));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink stores the link of a live, unlinked parish', N'1 -920001', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p1, @LegacyParishId = -920002;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink never overwrites a link', N'0', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetParishLink @ParishId = @p3, @LegacyParishId = -920001;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetParishLink refuses a legacy parish another parish has', N'-1', @t);
INSERT #par EXEC dbo.usp_LegacySync_GetParish @ParishId = @p1;
SELECT @t = CONCAT(Code, N'|', Phone, N'|', LegacyParishId, N'|', LegacyDioceseId) FROM #par;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetParish: values, the mobile when there is no landline, both links', N'ZZX1|5550002|-920001|920001', @t);
DELETE #par; INSERT #par EXEC dbo.usp_LegacySync_GetParish @ParishId = @p3;
SELECT @t = CONCAT(ISNULL(CAST(LegacyParishId AS nvarchar(20)), N'NULL'), N'|', ISNULL(CAST(LegacyDioceseId AS nvarchar(20)), N'NULL')) FROM #par;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetParish of a parish of an unlinked diocese: no links', N'NULL|NULL', @t);
DELETE #pending; INSERT #pending EXEC dbo.usp_LegacySync_GetPendingParishes @DioceseId = @a, @MaxRows = 100;
SET @t = CAST((SELECT COUNT(1) FROM #pending) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'GetPendingParishes no longer lists a linked parish', N'1', @t);

-- ===== accounts =====
INSERT #usr EXEC dbo.usp_LegacySync_GetUser @UserId = @u2;
SELECT @t = CONCAT(Email, N'|', IsUsable, N'|', LegacyDioceseId, N'|', ISNULL(CAST(LegacySiteLoginId AS nvarchar(20)), N'NULL')) FROM #usr;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetUser: a usable account of a linked diocese without a login', N'bea@zzx.local|1|920001|NULL', @t);
SET @t = CASE WHEN EXISTS (SELECT 1 FROM tempdb.sys.columns WHERE object_id = OBJECT_ID(N'tempdb..#usr') AND name LIKE N'%Password%') THEN N'has password' ELSE N'no password' END;
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetUser returns no password column', N'no password', @t);
INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @u2;
SELECT @t = CONCAT(LegacyDioceseId, N'|', ISNULL(CAST(LegacySiteLoginId AS nvarchar(20)), N'NULL'), N'|', UserSyncDue) FROM #guard;
INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get: account without a login -> no login, sync due', N'920001|NULL|1', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetUserLink @UserId = @u2, @LegacyDioceseId = 920001, @LegacySiteLoginId = 9202, @LegacyUserId = 9302;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT CONCAT(LegacyDioceseId, N'/', LegacySiteLoginId, N'/', LegacyUserId) FROM dbo.LegacyUserXref WHERE UserId = @u2));
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetUserLink stores the account''s own login', N'1 920001/9202/9302', @t);
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @u2;
SELECT @t = CONCAT(LegacyDioceseId, N'|', LegacySiteLoginId, N'|', UserSyncDue) FROM #guard;
INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get: login in use, nothing due', N'920001|9202|0', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetUserLink @UserId = @u3, @LegacyDioceseId = 920001, @LegacySiteLoginId = 9202;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', (SELECT COUNT(1) FROM dbo.LegacyUserXref WHERE UserId = @u3), N' ', @@TRANCOUNT);
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetUserLink refuses a login another account has (caller''s transaction kept)', N'-1 0 1', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetUserLink @UserId = -1, @LegacyDioceseId = 920001, @LegacySiteLoginId = 9299;
SET @t = CAST((SELECT LinkResult FROM #link) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetUserLink of an unknown account', N'0', @t);
UPDATE dbo.UserDetails SET FirstName = N'Beatrice', UpdatedAt = DATEADD(SECOND, 5, SYSUTCDATETIME()) WHERE Id = @u2;
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @u2;
SELECT @t = CONCAT(LegacySiteLoginId, N'|', UserSyncDue) FROM #guard;
INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get: account changed after the sync -> login kept, sync due', N'9202|1', @t);
UPDATE dbo.UserDetails SET IsLocked = 1 WHERE Id = @u2;
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @u2;
DELETE #usr; INSERT #usr EXEC dbo.usp_LegacySync_GetUser @UserId = @u2;
DELETE #removed; INSERT #removed EXEC dbo.usp_LegacySync_GetRemovedUsers @MaxRows = 100000;
SELECT @t = CONCAT(ISNULL(CAST(LegacySiteLoginId AS nvarchar(20)), N'NULL'), N'|', UserSyncDue, N'|', (SELECT COUNT(1) FROM #removed WHERE LegacySiteLoginId = 9202), N'|', (SELECT IsUsable FROM #usr)) FROM #guard;
INSERT #r (CaseName, Expected, Actual) VALUES (N'a locked account: no login handed out, its login reported as removed, GetUser not usable', N'NULL|1|1|0', @t);
UPDATE dbo.UserDetails SET IsLocked = 0 WHERE Id = @u2;
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @b, @UserId = @u2;
SET @t = CAST((SELECT COUNT(1) FROM #guard) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get for an unlinked diocese: no row', N'0', @t);

-- ===== removed accounts =====
UPDATE dbo.UserDetails SET IsActive = 0 WHERE Id = @u2;
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @admin;
SELECT @t = CONCAT(LegacySiteLoginId, N'|', UserSyncDue) FROM #guard;
INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get of the administrator: own login, nothing due (removed logins are the sweep''s job)', N'9201|0', @t);
DELETE #removed; INSERT #removed EXEC dbo.usp_LegacySync_GetRemovedUsers @MaxRows = 100000;
SET @t = (SELECT CONCAT(COUNT(1), N' ', MIN(LegacySiteLoginId), N' ', CASE WHEN MIN(UserId) = @u2 THEN N'bea' ELSE N'other' END) FROM #removed WHERE LegacySiteLoginId BETWEEN 9200 AND 9299);
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetRemovedUsers lists the deactivated account''s login only', N'1 9202 bea', @t);
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySync_SetUserDisabled @UserId = @u2, @LegacySiteLoginId = 9202;
SET @t = CONCAT((SELECT RowsAffected FROM #rows), N' ', CASE WHEN (SELECT DisabledAt FROM dbo.LegacyUserXref WHERE UserId = @u2) IS NULL THEN N'open' ELSE N'disabled' END);
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetUserDisabled marks the login disabled', N'1 disabled', @t);
DELETE #rows; INSERT #rows EXEC dbo.usp_LegacySync_SetUserDisabled @UserId = @u2, @LegacySiteLoginId = 9202;
SET @t = CAST((SELECT RowsAffected FROM #rows) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'SetUserDisabled of a disabled login changes nothing', N'0', @t);
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @admin;
DELETE #removed; INSERT #removed EXEC dbo.usp_LegacySync_GetRemovedUsers @MaxRows = 100000;
SET @t = CAST((SELECT COUNT(1) FROM #removed WHERE LegacySiteLoginId BETWEEN 9200 AND 9299) AS nvarchar(20)); INSERT #r (CaseName, Expected, Actual) VALUES (N'GetRemovedUsers: no removed login left', N'0', @t);
UPDATE dbo.UserDetails SET IsActive = 1 WHERE Id = @u2;
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @u2;
SELECT @t = CONCAT(ISNULL(CAST(LegacySiteLoginId AS nvarchar(20)), N'NULL'), N'|', UserSyncDue) FROM #guard;
INSERT #r (CaseName, Expected, Actual) VALUES (N'LegacyLink_Get: a reactivated account with a disabled login -> no login, sync due', N'NULL|1', @t);
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetUserLink @UserId = @u2, @LegacyDioceseId = 920001, @LegacySiteLoginId = 9202, @LegacyUserId = 9302;
SET @t = CONCAT((SELECT LinkResult FROM #link), N' ', CASE WHEN (SELECT DisabledAt FROM dbo.LegacyUserXref WHERE UserId = @u2) IS NULL THEN N'open' ELSE N'disabled' END);
INSERT #r (CaseName, Expected, Actual) VALUES (N'SetUserLink after a re-enable clears DisabledAt', N'1 open', @t);
UPDATE dbo.UserDetails SET DioceseId = @b WHERE Id = @u3;
DELETE #link; INSERT #link EXEC dbo.usp_LegacySync_SetUserLink @UserId = @u3, @LegacyDioceseId = 920001, @LegacySiteLoginId = 9203;
DELETE #removed; INSERT #removed EXEC dbo.usp_LegacySync_GetRemovedUsers @MaxRows = 100000;
SET @t = (SELECT CONCAT(COUNT(1), N' ', MIN(LegacySiteLoginId)) FROM #removed WHERE LegacySiteLoginId BETWEEN 9200 AND 9299);
INSERT #r (CaseName, Expected, Actual) VALUES (N'GetRemovedUsers lists the login of an account moved to an unlinked diocese', N'1 9203', @t);

-- ===== closed diocese, cascade =====
UPDATE dbo.Diocese SET IsClosed = 1 WHERE Id = @a;
DELETE #guard; INSERT #guard EXEC Diocese.usp_LegacyLink_Get @DioceseId = @a, @UserId = @u2;
DELETE #usr; INSERT #usr EXEC dbo.usp_LegacySync_GetUser @UserId = @u2;
SET @t = CONCAT((SELECT COUNT(1) FROM #guard), N' ', ISNULL((SELECT CAST(LegacyDioceseId AS nvarchar(20)) FROM #usr), N'NULL'));
INSERT #r (CaseName, Expected, Actual) VALUES (N'a closed diocese: LegacyLink_Get gives no row, GetUser no legacy diocese', N'0 NULL', @t);
DELETE FROM dbo.Parish WHERE Id = @m1;
DELETE FROM dbo.Parish WHERE Id = @p1;
DELETE FROM dbo.UserDetails WHERE Id = @u3;
SET @t = CONCAT((SELECT COUNT(1) FROM dbo.LegacyParishXref WHERE LegacyParishId = -920001), N'/', (SELECT COUNT(1) FROM dbo.LegacyUserXref WHERE LegacySiteLoginId = 9203));
INSERT #r (CaseName, Expected, Actual) VALUES (N'removing a parish or an account removes only its mapping (ON DELETE CASCADE)', N'0/0', @t);

SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(1) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed FROM #r;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ Xref%') AS LeftDioceses, (SELECT COUNT(1) FROM dbo.Parish WHERE Code LIKE N'ZZX%') AS LeftParishes,
    (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'%@zzx.local') AS LeftUsers, (SELECT COUNT(1) FROM dbo.LegacyUserXref WHERE LegacySiteLoginId BETWEEN 9200 AND 9299) AS LeftLogins;

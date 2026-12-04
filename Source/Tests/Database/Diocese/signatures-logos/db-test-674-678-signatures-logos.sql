-- Database test of scripts 674 to 678 (one signature per sign-in account, one logo per diocese and parish; owner decision 2026-12-02): every rule in ONE transaction
-- that is rolled back at the end, with fictional data (two temporary dioceses, a parish, a mission parish, four accounts). Nothing is left behind. Each case prints
-- Seq, CaseName, Expected, Actual, Pass.
-- Covered: dbo.usp_UserSignature_Manage (own, diocese and parish scopes, a Member refused, another diocese refused, replace returns the previous file, clear,
-- unknown ActionId), Diocese.usp_PersonFile_Manage v2 (the pastor signature is the account signature), Diocese.usp_ParishLogo_Manage (set, replace, get, clear,
-- another diocese and a mission parish refused), Diocese.usp_DioceseSetting_Manage v2 (the logo is dbo.Diocese.LogoFileName), and the five certificate procedures
-- returning PastorSignatureFileName (script 678, checked on the procedure text).
-- Run after 674 to 678: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-674-678-signatures-logos.sql      (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #o (Result int, PreviousFileName nvarchar(260));
CREATE TABLE #n (FileName nvarchar(260));
CREATE TABLE #pf (PhotoFileName nvarchar(260), SignatureFileName nvarchar(260));
CREATE TABLE #ds (Result int, StoredFileName nvarchar(255));
CREATE TABLE #df (LogoFileName nvarchar(255), SignatureFileName nvarchar(255));
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(300), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @d int, @d2 int, @p int, @pm int, @pastor int, @staff int, @member int, @other int, @error nvarchar(400);

INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Signature Test Diocese', N'America/New_York'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'ZZ Signature Other Diocese', N'America/New_York'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'ZSIG1', N'ZZ Signature Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550100', N'office@zzsig.test', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p, N'ZSIG1-M', N'ZZ Signature Mission', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'5550101', N'mission@zzsig.test', 0); SET @pm = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.sig.pastor@test.local', 0x01, N'Paul', N'Pastor', 6); SET @pastor = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, NULL, N'zz.sig.staff@test.local', 0x01, N'Sara', N'Staff', 7); SET @staff = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.sig.member@test.local', 0x01, N'Mia', N'Member', 10); SET @member = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d2, NULL, N'zz.sig.other@test.local', 0x01, N'Otto', N'Other', 7); SET @other = SCOPE_IDENTITY();
INSERT INTO Diocese.Person (UserId, DioceseId) VALUES (@pastor, @d);
UPDATE dbo.Parish SET PastorId = @pastor WHERE Id = @p;

-- dbo.usp_UserSignature_Manage: own scope
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @staff, @FileName = N'a.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 own set: Result 1, no previous, column and UpdatedBy set', N'1||a.png|1',
    CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o), N'|', (SELECT SignatureFileName FROM dbo.UserDetails WHERE Id = @staff), N'|', (SELECT CASE WHEN UpdatedBy = @staff AND UpdatedAt IS NOT NULL THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @staff)); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @staff, @FileName = N'b.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 own replace: the previous file is returned', N'1|a.png', CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o)); DELETE FROM #o;
INSERT INTO #n EXEC dbo.usp_UserSignature_Manage @ActionId = 1, @UserId = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 own get: the file name', N'b.png', (SELECT FileName FROM #n); DELETE FROM #n;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @member, @FileName = N'm.png', @UpdatedBy = @member;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 own set: a Member is refused (0), nothing stored', N'0|1', CONCAT((SELECT Result FROM #o), N'|', (SELECT CASE WHEN SignatureFileName IS NULL THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @member)); DELETE FROM #o;
INSERT INTO #n EXEC dbo.usp_UserSignature_Manage @ActionId = 1, @UserId = @member;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 own get: a Member has no row', N'0', (SELECT CAST(COUNT(1) AS nvarchar(5)) FROM #n); DELETE FROM #n;

-- diocese and parish scopes
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @pastor, @DioceseId = @d, @FileName = N'p.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 diocese scope: an account of the diocese posted to a parish (1)', N'1', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @other, @DioceseId = @d, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 diocese scope: an account of another diocese is refused (0)', N'0|1', CONCAT((SELECT Result FROM #o), N'|', (SELECT CASE WHEN SignatureFileName IS NULL THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @other)); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @member, @DioceseId = @d, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 diocese scope: a Member is refused (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @pastor, @ParishId = @p, @FileName = N'p2.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 parish scope: an account of the parish (1, previous p.png)', N'1|p.png', CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o)); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @staff, @ParishId = @p, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 parish scope: an account without that parish is refused (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 2, @UserId = @pastor, @ParishId = 0, @DioceseId = @d, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 parish scope 0 (a token without a parish) matches no account (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;

-- clear and unknown action
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 3, @UserId = @staff, @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 clear: Result 1 with the cleared file, column NULL', N'1|b.png|1', CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o), N'|', (SELECT CASE WHEN SignatureFileName IS NULL THEN 1 ELSE 0 END FROM dbo.UserDetails WHERE Id = @staff)); DELETE FROM #o;
INSERT INTO #o EXEC dbo.usp_UserSignature_Manage @ActionId = 3, @UserId = @staff, @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'674 clear again: Result 1, no previous file', N'1|', CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o)); DELETE FROM #o;
BEGIN TRY
    EXEC dbo.usp_UserSignature_Manage @ActionId = 4, @UserId = @staff;
    SET @error = N'no error';
END TRY
BEGIN CATCH
    SET @error = CAST(ERROR_NUMBER() AS nvarchar(10));
END CATCH;
INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'674 unknown ActionId: THROW 50001', N'50001', @error);

-- Diocese.usp_PersonFile_Manage v2: the pastor signature is the account signature
INSERT INTO #pf EXEC Diocese.usp_PersonFile_Manage @ActionId = 5, @DioceseId = @d, @Id = @pastor;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'675 get names: SignatureFileName is the account signature', N'p2.png', (SELECT SignatureFileName FROM #pf); DELETE FROM #pf;
INSERT INTO #o EXEC Diocese.usp_PersonFile_Manage @ActionId = 2, @DioceseId = @d, @Id = @pastor, @FileName = N'p3.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'675 set signature: writes dbo.UserDetails, returns the previous file, Person column untouched', N'1|p2.png|p3.png|1',
    CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o), N'|', (SELECT SignatureFileName FROM dbo.UserDetails WHERE Id = @pastor), N'|', (SELECT CASE WHEN SignatureFileName IS NULL THEN 1 ELSE 0 END FROM Diocese.Person WHERE UserId = @pastor)); DELETE FROM #o;
INSERT INTO #o EXEC Diocese.usp_PersonFile_Manage @ActionId = 2, @DioceseId = @d, @Id = @staff, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'675 set signature: an account that is not a pastor is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;

-- Diocese.usp_ParishLogo_Manage
INSERT INTO #o EXEC Diocese.usp_ParishLogo_Manage @ActionId = 2, @DioceseId = @d, @Id = @p, @FileName = N'l1.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'677 set: Result 1, dbo.Parish.LogoFileName set', N'1|l1.png', CONCAT((SELECT Result FROM #o), N'|', (SELECT LogoFileName FROM dbo.Parish WHERE Id = @p)); DELETE FROM #o;
INSERT INTO #o EXEC Diocese.usp_ParishLogo_Manage @ActionId = 2, @DioceseId = @d, @Id = @p, @FileName = N'l2.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'677 replace: the previous file is returned', N'1|l1.png', CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o)); DELETE FROM #o;
INSERT INTO #n EXEC Diocese.usp_ParishLogo_Manage @ActionId = 1, @DioceseId = @d, @Id = @p;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'677 get: the file name', N'l2.png', (SELECT FileName FROM #n); DELETE FROM #n;
INSERT INTO #o EXEC Diocese.usp_ParishLogo_Manage @ActionId = 2, @DioceseId = @d2, @Id = @p, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'677 set: a parish of another diocese is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;
INSERT INTO #o EXEC Diocese.usp_ParishLogo_Manage @ActionId = 2, @DioceseId = @d, @Id = @pm, @FileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'677 set: a mission parish is not found (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #o); DELETE FROM #o;

-- script 678: the certificate procedures return the parish priest's signature (the header result set of ActionId 7)
INSERT INTO @r (CaseName, Expected, Actual)
SELECT N'678 ' + o.name + N': ActionId 7 returns PastorSignatureFileName', N'1', CAST(CASE WHEN OBJECT_DEFINITION(o.object_id) LIKE N'%u.SignatureFileName AS PastorSignatureFileName%' THEN 1 ELSE 0 END AS nvarchar(5))
FROM sys.objects AS o
WHERE o.schema_id = SCHEMA_ID(N'Parish') AND o.name IN (N'usp_Baptism_Manage', N'usp_Eucharist_Manage', N'usp_Confirmation_Manage', N'usp_Matrimony_Manage', N'usp_Funeral_Manage');

INSERT INTO #o EXEC Diocese.usp_ParishLogo_Manage @ActionId = 3, @DioceseId = @d, @Id = @p, @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'677 clear: Result 1 with the cleared file, column NULL', N'1|l2.png|1', CONCAT((SELECT Result FROM #o), N'|', (SELECT PreviousFileName FROM #o), N'|', (SELECT CASE WHEN LogoFileName IS NULL THEN 1 ELSE 0 END FROM dbo.Parish WHERE Id = @p)); DELETE FROM #o;

-- Diocese.usp_DioceseSetting_Manage v2: the General Settings logo is dbo.Diocese.LogoFileName
INSERT INTO #ds EXEC Diocese.usp_DioceseSetting_Manage @ActionId = 6, @DioceseId = @d, @StoredFileName = N'd1.png', @UpdatedBy = @staff;
INSERT INTO #ds EXEC Diocese.usp_DioceseSetting_Manage @ActionId = 6, @DioceseId = @d, @StoredFileName = N'd2.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'676 save logo twice: dbo.Diocese.LogoFileName, the previous file returned', N'd2.png|d1.png',
    CONCAT((SELECT LogoFileName FROM dbo.Diocese WHERE Id = @d), N'|', (SELECT TOP (1) StoredFileName FROM #ds WHERE StoredFileName IS NOT NULL)); DELETE FROM #ds;
INSERT INTO #df EXEC Diocese.usp_DioceseSetting_Manage @ActionId = 8, @DioceseId = @d;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'676 files: the logo read from dbo.Diocese', N'd2.png', (SELECT LogoFileName FROM #df); DELETE FROM #df;
INSERT INTO #ds EXEC Diocese.usp_DioceseSetting_Manage @ActionId = 6, @DioceseId = -1, @StoredFileName = N'x.png', @UpdatedBy = @staff;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'676 save logo: a diocese that does not exist (0)', N'0', (SELECT CAST(Result AS nvarchar(5)) FROM #ds); DELETE FROM #ds;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM @r ORDER BY Seq;
GO

ROLLBACK TRANSACTION;
GO

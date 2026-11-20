-- Plan check of the RC6 procedures (scripts 352 to 354) at volume (backend-api-standards 0.28), worst case for the portal: ONE men's congregation present in 100 fictional
-- dioceses (two provinces of 50 presences each), 1,000 members per presence (100,000 dbo.ReligiousPerson and dbo.CongregationMember rows), 10 houses per presence (1,000
-- houses), one current residence per member (100,000 assignments), one open absence for every 5th member (20,000; half of them overdue), and 2,000 portal accounts of the
-- congregation (dbo.UserDetails + dbo.CongregationUser).
-- Everything is inside ONE transaction that is rolled back. Each measured call runs with SET STATISTICS IO / TIME ON; the logical reads per table are in the messages; the
-- expected access of each call is in its PRINT line and the measured result is in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-353-congregation-portal.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @t date = CAST(GETDATE() AS date);

DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Diocese (Name, CountryId) OUTPUT inserted.Id, inserted.Id INTO @dio (Id, k) SELECT CONCAT(N'ZZ RC6 Plan Diocese ', RIGHT(CONCAT(N'00', i), 3)), @country FROM n;
UPDATE d SET k = x.rn FROM @dio AS d INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM @dio) AS x ON x.Id = d.Id;

DECLARE @c int, @vA int, @vB int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC6 Plan Congregation', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC6 Plan Province A'); SET @vA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC6 Plan Province B'); SET @vB = SCOPE_IDENTITY();

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn)
SELECT d.Id, @c, CASE WHEN d.k <= 50 THEN @vA ELSE @vB END, '2000-01-01' FROM @dio AS d;

;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8, d.Id, CONCAT(N'First', n.i), CONCAT(N'Zzpsix', RIGHT(CONCAT(N'0000', n.i), 4)), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc6.plan.', d.k, N'.', n.i, N'@example.org'),
       N'Line', N'Town', N'00001', @country
FROM @dio AS d CROSS JOIN n;

INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus, PerpetualProfessionDate)
SELECT p.Id, r.Id, '1990-01-01', 1 + r.Id % 3, CASE WHEN r.Id % 4 = 0 THEN NULL ELSE '2000-01-01' END
FROM dbo.ReligiousPerson AS r INNER JOIN @dio AS d ON d.Id = r.DioceseId INNER JOIN dbo.CongregationPresence AS p ON p.DioceseId = d.Id AND p.CongregationId = @c;

;WITH h AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City)
SELECT p.Id, CONCAT(N'House ', h.i), 1, N'Town' FROM dbo.CongregationPresence AS p CROSS JOIN h WHERE p.CongregationId = @c;

;WITH mh AS (SELECT m.Id AS MemberId, m.PresenceId, ROW_NUMBER() OVER (PARTITION BY m.PresenceId ORDER BY m.Id) AS rn
             FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.CongregationId = @c),
      hh AS (SELECT h.Id AS HouseId, h.PresenceId, ROW_NUMBER() OVER (PARTITION BY h.PresenceId ORDER BY h.Id) AS hn
             FROM dbo.CongregationHouse AS h INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId WHERE p.CongregationId = @c)
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate)
SELECT mh.MemberId, 1, hh.HouseId, 7, '2015-01-01'
FROM mh INNER JOIN hh ON hh.PresenceId = mh.PresenceId AND hh.hn = (mh.rn - 1) % 10 + 1;

INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate)
SELECT m.Id, 2, @country, N'Away City', DATEADD(day, -20, @t), CASE WHEN m.Id % 10 = 0 THEN DATEADD(day, -2, @t) ELSE DATEADD(day, 30, @t) END
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.CongregationId = @c AND m.Id % 5 = 0;

DECLARE @houseOne int = (SELECT MIN(h.Id) FROM dbo.CongregationHouse AS h INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId WHERE p.CongregationId = @c AND p.ProvinceId = @vA);
DECLARE @presenceOne int = (SELECT PresenceId FROM dbo.CongregationHouse WHERE Id = @houseOne);

;WITH n AS (SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.UserDetails (Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasCongregationPortalAccess)
SELECT CONCAT(N'zz.rc6.plan.user.', i, N'@example.org'), 0x00, CONCAT(N'User', i), N'Zzpsixuser', 8, 1 FROM n;
INSERT INTO dbo.CongregationUser (UserId, CongregationId, ProvinceId, HouseId, PortalRole)
SELECT u.Id, @c, CASE WHEN u.Id % 2 = 0 THEN @vA ELSE @vB END, CASE WHEN u.Id % 2 = 0 THEN @houseOne END, CASE WHEN u.Id % 2 = 0 THEN 2 ELSE 1 END
FROM dbo.UserDetails AS u WHERE u.Email LIKE N'zz.rc6.plan.user.%';
DECLARE @someUser int = (SELECT MAX(UserId) FROM dbo.CongregationUser WHERE CongregationId = @c AND PortalRole = 2);
DECLARE @someEmail nvarchar(255) = (SELECT Email FROM dbo.UserDetails WHERE Id = @someUser);

UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.CongregationHouse;
UPDATE STATISTICS dbo.CongregationAssignment;
UPDATE STATISTICS dbo.CongregationAbsence;
UPDATE STATISTICS dbo.CongregationUser;
UPDATE STATISTICS dbo.CongregationPresence;

SELECT (SELECT COUNT(1) FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.CongregationId = @c) AS Members,
       (SELECT COUNT(1) FROM dbo.CongregationUser WHERE CongregationId = @c) AS Accounts;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;

PRINT '=== P1 dashboard, whole congregation (Provincial without province): 100,000 members read once through IX_CongregationMember_List per presence; absences by IX_CongregationAbsence_Open seeks';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 1, @CongregationId = @c;
PRINT '=== P2 dashboard, province A (50,000 members)';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA;
PRINT '=== P3 dashboard, Local Superior of one house (one presence of 1,000 members, the residents through UX_CongregationAssignment_CurrentResidence)';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @houseOne;
PRINT '=== Q1 presence list, page of 100 sorted by diocese: 100 presences, counts for the page rows only';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 2, @CongregationId = @c, @PageNumber = 1, @PageSize = 100, @SortBy = N'diocese';
PRINT '=== Q2 presence list, page of 10';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 2, @CongregationId = @c, @PageNumber = 2, @PageSize = 10;
PRINT '=== Q3 presence get';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 3, @CongregationId = @c, @Id = @presenceOne;
PRINT '=== O1 house options without presence (1,000 houses)';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 4, @CongregationId = @c;
PRINT '=== O2 house options of one presence with a parish prefix';
EXEC dbo.usp_CongregationPortal_Manage @ActionId = 4, @CongregationId = @c, @PresenceId = @presenceOne, @Search = N'S';
PRINT '=== U1 user list, page 1 of 10, whole congregation (2,000 accounts through IX_CongregationUser_CongregationId)';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @PageNumber = 1, @PageSize = 10;
PRINT '=== U2 user list of province A, role 2, search prefix';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 5, @CongregationId = @c, @ScopeProvinceId = @vA, @Role = 2, @Search = N'User1', @PageNumber = 1, @PageSize = 10;
PRINT '=== U3 user get';
EXEC dbo.usp_CongregationUser_Manage @ActionId = 4, @CongregationId = @c, @Id = @someUser;
PRINT '=== A1 sign-in look-up by e-mail (UX_UserDetails_Email, UX_CongregationUser_UserId)';
EXEC dbo.usp_CongregationAuthentication_Manage @ActionId = 1, @Email = @someEmail, @Password = N'Wrong!Pass1';
PRINT '=== A2 access check look-up by id';
EXEC dbo.usp_CongregationAuthentication_Manage @ActionId = 1, @UserId = @someUser;

SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC6 Plan%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.rc6.plan.%') AS LeftoverAccounts;
GO

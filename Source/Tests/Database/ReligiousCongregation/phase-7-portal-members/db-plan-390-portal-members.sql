-- Plan check of the RC7 portal procedures (scripts 393 to 402) and the Diocese procedures changed by RC7 (400 Parish view v3, 401 presence v6) at volume (backend-api-standards
-- 0.28), worst case for the portal: ONE men's congregation present in 100 fictional dioceses (two provinces of 50 presences each), 1,000 members per presence (100,000
-- dbo.ReligiousPerson and dbo.CongregationMember rows), 10 houses per presence, one current residence per member (100,000 assignments), one open absence for every 5th member
-- (20,000), plus for every 20th member a Pending kind 4 assignment to a parish of its diocese (5,000), one work and one Pending parish link per presence.
-- Everything is inside ONE transaction that is rolled back. Each measured call runs with SET STATISTICS IO / TIME ON; the logical reads per table are in the messages; the
-- measured result is in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-390-portal-members.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @t date = CAST(GETDATE() AS date);

DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Diocese (Name, CountryId) OUTPUT inserted.Id, inserted.Id INTO @dio (Id, k) SELECT CONCAT(N'ZZ RC7 Plan Diocese ', RIGHT(CONCAT(N'00', i), 3)), @country FROM n;
UPDATE d SET k = x.rn FROM @dio AS d INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM @dio) AS x ON x.Id = d.Id;

DECLARE @c int, @vA int, @vB int;
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) VALUES (1, N'ZZ RC7 Plan Congregation', 1, 1); SET @c = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC7 Plan Province A'); SET @vA = SCOPE_IDENTITY();
INSERT INTO dbo.CongregationProvince (CongregationId, Name) VALUES (@c, N'ZZ RC7 Plan Province B'); SET @vB = SCOPE_IDENTITY();

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn)
SELECT d.Id, @c, CASE WHEN d.k <= 50 THEN @vA ELSE @vB END, '2000-01-01' FROM @dio AS d;

;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8, d.Id, CONCAT(N'First', n.i), CONCAT(N'Zzpseven', RIGHT(CONCAT(N'0000', n.i), 4)), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc7.plan.', d.k, N'.', n.i, N'@example.org'),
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

DECLARE @dioceseOne int = (SELECT DioceseId FROM dbo.CongregationPresence WHERE Id = @presenceOne);
DECLARE @memberOne int = (SELECT MIN(Id) FROM dbo.CongregationMember WHERE PresenceId = @presenceOne);
DECLARE @role int = (SELECT TOP (1) Id FROM dbo.CongregationRole WHERE AppliesTo = 2 AND Id <> 19 ORDER BY Id);

INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
SELECT d.Id, CONCAT(N'ZZRC7P', d.k), CONCAT(N'ZZ RC7 Plan Parish ', d.k), N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000' FROM @dio AS d;
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, StartDate, ApprovalStatus)
SELECT m.Id, 4, pa.Id, @role, '2020-01-01', 1
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId INNER JOIN dbo.Parish AS pa ON pa.DioceseId = p.DioceseId AND pa.Code LIKE N'ZZRC7P%'
WHERE p.CongregationId = @c AND m.Id % 20 = 0;
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, ApprovalStatus)
SELECT p.Id, pa.Id, 1, '2020-01-01', 1 FROM dbo.CongregationPresence AS p INNER JOIN dbo.Parish AS pa ON pa.DioceseId = p.DioceseId AND pa.Code LIKE N'ZZRC7P%' WHERE p.CongregationId = @c;
INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name) SELECT p.Id, 1, N'ZZ RC7 Plan Work' FROM dbo.CongregationPresence AS p WHERE p.CongregationId = @c;
DECLARE @parishOne int = (SELECT Id FROM dbo.Parish WHERE DioceseId = @dioceseOne AND Code LIKE N'ZZRC7P%');

UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.CongregationHouse;
UPDATE STATISTICS dbo.CongregationAssignment;
UPDATE STATISTICS dbo.CongregationAbsence;
UPDATE STATISTICS dbo.CongregationPresence;
UPDATE STATISTICS dbo.CongregationParish;
UPDATE STATISTICS dbo.ReligiousPerson;

SELECT (SELECT COUNT(1) FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.CongregationId = @c) AS Members,
       (SELECT COUNT(1) FROM dbo.CongregationAssignment WHERE ApprovalStatus = 1) AS PendingAssignments;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;

PRINT '=== H1 house list, whole congregation (1,000 houses), page 1 of 10';
EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 5, @CongregationId = @c, @PageSize = 10;
PRINT '=== H2 house get through the Diocese procedure';
EXEC dbo.usp_CongregationPortalHouse_Manage @ActionId = 4, @CongregationId = @c, @Id = @houseOne;
PRINT '=== M1 member list, whole congregation (100,000 members), page 1 of 10 by name';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 5, @CongregationId = @c, @PageSize = 10;
PRINT '=== M2 member list, one presence (1,000 members), page 1 of 10';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @PresenceId = @presenceOne, @PageSize = 10;
PRINT '=== M3 member list, Local Superior of one house (100 residents)';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 5, @CongregationId = @c, @ProvinceId = @vA, @HouseId = @houseOne, @PageSize = 10;
PRINT '=== M4 member list, whole congregation, last name prefix';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 5, @CongregationId = @c, @Search = N'Zzpseven0001', @PageSize = 10;
PRINT '=== M5 member get';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 4, @CongregationId = @c, @Id = @memberOne;
PRINT '=== M6 transfer history';
EXEC dbo.usp_CongregationPortalMember_Manage @ActionId = 7, @CongregationId = @c, @Id = @memberOne;
PRINT '=== F1 formation list, province A (50,000 members)';
EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 1, @CongregationId = @c, @ProvinceId = @vA, @PageSize = 10;
PRINT '=== F2 formation list, one presence';
EXEC dbo.usp_CongregationPortalFormation_Manage @ActionId = 1, @CongregationId = @c, @PresenceId = @presenceOne, @PageSize = 10;
PRINT '=== A1 assignment list, Pending (5,000 of 105,000 rows), page 1';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 6, @CongregationId = @c, @ApprovalStatus = 1, @PageSize = 10;
PRINT '=== A2 assignment list, one presence';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 6, @CongregationId = @c, @PresenceId = @presenceOne, @PageSize = 10;
PRINT '=== A3 assignment list, one member';
EXEC dbo.usp_CongregationPortalAssignment_Manage @ActionId = 6, @CongregationId = @c, @MemberId = @memberOne, @PageSize = 10;
PRINT '=== B1 absence list, whole congregation, Away Now (20,000)';
EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 6, @CongregationId = @c, @Status = 2, @PageSize = 10;
PRINT '=== B2 absence list, one presence';
EXEC dbo.usp_CongregationPortalAbsence_Manage @ActionId = 6, @CongregationId = @c, @PresenceId = @presenceOne, @PageSize = 10;
PRINT '=== W1 work list, whole congregation (100 works)';
EXEC dbo.usp_CongregationPortalWork_Manage @ActionId = 5, @CongregationId = @c, @PageSize = 10;
PRINT '=== L1 parish link list, Pending (100)';
EXEC dbo.usp_CongregationPortalParish_Manage @ActionId = 1, @CongregationId = @c, @ApprovalStatus = 1, @PageSize = 10;
PRINT '=== V1 Parish view v3 action 2 (religious serving) of a parish with 50 Pending kind 4 rows';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @dioceseOne, @ParishId = @parishOne;
PRINT '=== V2 Parish view v3 action 1 (the Pending link is not current)';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @dioceseOne, @ParishId = @parishOne;
PRINT '=== G1 Diocese presence get v6';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @dioceseOne, @CongregationType = 1, @Id = @presenceOne;

SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC7 Plan%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC7 Plan%') AS LeftoverDioceses;
GO

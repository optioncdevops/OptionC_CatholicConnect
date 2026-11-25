-- Plan check of dbo.usp_CongregationReport_Get (script 420) and Diocese.usp_Dashboard_Get v5 (script 421) at volume (backend-api-standards 0.28). Worst case for the Diocese reports:
-- ONE fictional diocese with 100 congregations present (50 men's, 50 women's), 1,000 members per presence (100,000 dbo.ReligiousPerson and dbo.CongregationMember rows), 10 houses
-- per presence (1,000 houses) and one current residence per member (100,000 assignments), 5 works per presence (500), one open absence for every 5th member (20,000; one in ten of
-- them overdue, one in five abroad), and one open temporary assignment for every 5th member with an expected end spread over -30 to +334 days (20,000; about 1,600 within 30 days).
-- The portal calls read congregation 1 of the set (one presence of 1,000 members) as a Provincial and as the Local Superior of its first house.
-- Everything is inside ONE transaction that is rolled back. Each measured call runs with SET STATISTICS IO / TIME ON; the logical reads per table are in the messages; the
-- expected access of each call is in its PRINT line and the measured result is in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-420-congregation-report.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @abroad int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 AND Id <> @country ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @t date = CAST(GETDATE() AS date);

DECLARE @d int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ RC9 Plan Diocese', @country); SET @d = SCOPE_IDENTITY();

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm)
SELECT CASE WHEN i <= 50 THEN 1 ELSE 2 END, CONCAT(N'ZZ RC9 Plan Congregation ', RIGHT(CONCAT(N'00', i), 3)), CONCAT(N'ZP', i), 1, 1 FROM n;

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ArrivedOn)
SELECT @d, c.Id, '2000-01-01' FROM dbo.Congregation AS c WHERE c.Name LIKE N'ZZ RC9 Plan Congregation %';

;WITH n AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT CASE WHEN c.CongregationType = 1 THEN 8 ELSE 9 END, @d, CONCAT(N'First', n.i), CONCAT(N'Zzpnine', RIGHT(CONCAT(N'0000', n.i), 4), N'P', p.Id), '1970-01-01', @desig, N'0000000000',
       CONCAT(N'zz.rc9.plan.', p.Id, N'.', n.i, N'@example.org'), N'Line', N'Town', N'00001', @country
FROM dbo.CongregationPresence AS p INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId CROSS JOIN n
WHERE p.DioceseId = @d;

INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus, PerpetualProfessionDate)
SELECT p.Id, r.Id, '1990-01-01', 1 + r.Id % 5, CASE WHEN r.Id % 4 = 0 THEN NULL ELSE '2000-01-01' END
FROM dbo.ReligiousPerson AS r
INNER JOIN dbo.CongregationPresence AS p ON p.DioceseId = @d AND r.LastName LIKE N'Zzpnine%' AND r.LastName = CONCAT(LEFT(r.LastName, 11), N'P', p.Id)
WHERE r.DioceseId = @d;

;WITH h AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City)
SELECT p.Id, CONCAT(N'House ', h.i), 1, N'Town' FROM dbo.CongregationPresence AS p CROSS JOIN h WHERE p.DioceseId = @d;

;WITH w AS (SELECT TOP (5) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name, City)
SELECT p.Id, 1, CONCAT(N'Work ', w.i), N'Town' FROM dbo.CongregationPresence AS p CROSS JOIN w WHERE p.DioceseId = @d;

;WITH mh AS (SELECT m.Id AS MemberId, m.PresenceId, ROW_NUMBER() OVER (PARTITION BY m.PresenceId ORDER BY m.Id) AS rn
             FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.DioceseId = @d),
      hh AS (SELECT h.Id AS HouseId, h.PresenceId, ROW_NUMBER() OVER (PARTITION BY h.PresenceId ORDER BY h.Id) AS hn
             FROM dbo.CongregationHouse AS h INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId WHERE p.DioceseId = @d)
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate)
SELECT mh.MemberId, 1, hh.HouseId, CASE WHEN mh.rn <= 10 THEN 1 ELSE 7 END, '2015-01-01'
FROM mh INNER JOIN hh ON hh.PresenceId = mh.PresenceId AND hh.hn = (mh.rn - 1) % 10 + 1;

INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, PlaceName, RoleId, StartDate, IsTemporary, ExpectedEndDate)
SELECT m.Id, 5, N'Plan Hospital', 10, '2020-01-01', 1, DATEADD(DAY, (m.Id / 5) % 365 - 30, @t)
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.DioceseId = @d AND m.Id % 5 = 1;

INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate)
SELECT m.Id, 2, CASE WHEN m.Id % 25 = 0 THEN @abroad ELSE @country END, N'Away City', DATEADD(DAY, -20, @t),
       CASE WHEN m.Id % 50 = 0 THEN DATEADD(DAY, -2, @t) ELSE DATEADD(DAY, 30, @t) END
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.DioceseId = @d AND m.Id % 5 = 0;

DECLARE @c1 int = (SELECT MIN(p.CongregationId) FROM dbo.CongregationPresence AS p WHERE p.DioceseId = @d);
DECLARE @p1 int = (SELECT p.Id FROM dbo.CongregationPresence AS p WHERE p.DioceseId = @d AND p.CongregationId = @c1);
DECLARE @h1 int = (SELECT MIN(h.Id) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = @p1);

UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.CongregationHouse;
UPDATE STATISTICS dbo.CongregationWork;
UPDATE STATISTICS dbo.CongregationAssignment;
UPDATE STATISTICS dbo.CongregationAbsence;
UPDATE STATISTICS dbo.CongregationPresence;

SELECT (SELECT COUNT(1) FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId WHERE p.DioceseId = @d) AS Members,
       (SELECT COUNT(1) FROM dbo.CongregationAbsence AS a INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        WHERE p.DioceseId = @d) AS Absences,
       (SELECT COUNT(1) FROM dbo.CongregationAssignment AS a INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId
        WHERE p.DioceseId = @d) AS Assignments;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;

PRINT '=== R1 summary, diocese, page 1 of 10 by congregation: 100 presences; house / member / away counts for all 100 (sortable), the other counts for the page rows only';
EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = @d, @PageNumber = 1, @PageSize = 10;
PRINT '=== R2 summary, diocese, page of 100 sorted by members descending (the largest page the API allows)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @DioceseId = @d, @PageNumber = 1, @PageSize = 100, @SortBy = N'members', @SortDescending = 1;
PRINT '=== R3 away members, diocese, page 1 (20,000 open absences: the open filtered index, member PK seeks)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = @d, @PageNumber = 1, @PageSize = 10;
PRINT '=== R4 away members, overdue only, abroad, search';
EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @DioceseId = @d, @Status = 2, @IsAbroad = 1, @Search = N'First1', @PageNumber = 1, @PageSize = 10;
PRINT '=== R5 assignments ending, 30 days (range seek of IX_CongregationAssignment_TemporaryOpen)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = @d, @Days = 30, @PageNumber = 1, @PageSize = 10;
PRINT '=== R6 assignments ending, 365 days sorted by member (20,000 rows)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @DioceseId = @d, @Days = 365, @SortBy = N'member', @PageNumber = 1, @PageSize = 10;
PRINT '=== R7 houses, diocese, page 1 (1,000 houses; residents and Local Superior for the page rows only)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 4, @DioceseId = @d, @PageNumber = 1, @PageSize = 10;
PRINT '=== R8 works, diocese, page 1 (500 works; head for the page rows only)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 10;
PRINT '=== P1 portal summary, Provincial of congregation 1 (one presence of 1,000 members)';
EXEC dbo.usp_CongregationReport_Get @ActionId = 1, @CongregationId = @c1;
PRINT '=== P2 portal away members, Local Superior of house 1';
EXEC dbo.usp_CongregationReport_Get @ActionId = 2, @CongregationId = @c1, @HouseId = @h1;
PRINT '=== P3 portal assignments ending, Provincial, 90 days';
EXEC dbo.usp_CongregationReport_Get @ActionId = 3, @CongregationId = @c1, @Days = 90;
PRINT '=== D1 dashboard v5 of the plan diocese (Congregations and Religious Away Now added)';
EXEC Diocese.usp_Dashboard_Get @DioceseId = @d, @RoleId = 1;

SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZ RC9 Plan%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC9 Plan%') AS LeftoverDioceses;
GO

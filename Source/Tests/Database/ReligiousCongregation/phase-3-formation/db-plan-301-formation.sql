-- Plan check of dbo.usp_CongregationFormation_Manage (script 301) at volume (backend-api-standards 0.28): 10 fictional dioceses, each with 10,000 religious men (100,000 people),
-- 100 presences of men's congregations, 100 members per presence (100,000 dbo.CongregationMember rows, statuses 1 to 5 in turn) and 3 formation rows per person
-- (300,000 dbo.ReligiousPersonFormation rows, the last one Temporary Professed). The measured presence has 100 members (40 of them Active or In Formation).
-- Everything is inside ONE transaction that is rolled back.
-- Each call runs with SET STATISTICS PROFILE / IO / TIME ON; read the PhysicalOp column for Table Scan, Clustered Index Scan or Key Lookup on dbo.CongregationMember,
-- dbo.ReligiousPerson and dbo.ReligiousPersonFormation and the logical reads per call. The expected plan of each call is in its PRINT line; the measured result is in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-301-formation.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
DECLARE @k int = 1, @id int;
WHILE @k <= 10
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (CONCAT(N'ZZ RC3 Plan Diocese ', @k)); SET @id = SCOPE_IDENTITY();
    INSERT INTO @dio VALUES (@k, @id);
    SET @k += 1;
END

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) SELECT 1, CONCAT(N'ZZP3 Congregation ', RIGHT(CONCAT(N'000', i), 3)), 1, 1 FROM n;

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId)
SELECT d.Id, c.Id FROM @dio AS d CROSS JOIN dbo.Congregation AS c WHERE c.Name LIKE N'ZZP3 Congregation %';

;WITH n AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8, d.Id, CONCAT(N'First', n.i), CONCAT(N'Zzplan', RIGHT(CONCAT(N'00000', n.i), 5)), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc3.plan.', d.k, N'.', n.i, N'@example.org'),
       N'Line', N'Town', N'00001', @country
FROM @dio AS d CROSS JOIN n;

;WITH pr AS (SELECT p.Id, p.DioceseId, ROW_NUMBER() OVER (PARTITION BY p.DioceseId ORDER BY p.Id) AS pn
             FROM dbo.CongregationPresence AS p INNER JOIN @dio AS d ON d.Id = p.DioceseId),
      rp AS (SELECT r.Id, r.DioceseId, ROW_NUMBER() OVER (PARTITION BY r.DioceseId ORDER BY r.Id) AS rn
             FROM dbo.ReligiousPerson AS r INNER JOIN @dio AS d ON d.Id = r.DioceseId)
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus)
SELECT pr.Id, rp.Id, DATEADD(day, rp.rn, '1990-01-01'), 1 + rp.rn % 5
FROM rp INNER JOIN pr ON pr.DioceseId = rp.DioceseId AND pr.pn = (rp.rn - 1) / 100 + 1;

;WITH s AS (SELECT * FROM (VALUES (1, 5, 0), (2, 7, 400), (3, 15, 800)) AS v (SortOrder, StageId, Offset))
INSERT INTO dbo.ReligiousPersonFormation (PersonId, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, SortOrder)
SELECT r.Id, s.StageId, N'Institution', N'Head', DATEADD(day, s.Offset + r.Id % 300, '2010-01-01'), DATEADD(day, s.Offset + r.Id % 300 + 300, '2010-01-01'), s.SortOrder
FROM dbo.ReligiousPerson AS r INNER JOIN @dio AS d ON d.Id = r.DioceseId CROSS JOIN s;

UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.ReligiousPerson;
UPDATE STATISTICS dbo.ReligiousPersonFormation;

DECLARE @d int = (SELECT Id FROM @dio WHERE k = 1);
DECLARE @p int = (SELECT MIN(Id) FROM dbo.CongregationPresence WHERE DioceseId = @d);
DECLARE @m int = (SELECT MIN(Id) FROM dbo.CongregationMember WHERE PresenceId = @p);
SELECT (SELECT COUNT(1) FROM dbo.CongregationMember) AS Members, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzplan%') AS People,
       (SELECT COUNT(1) FROM dbo.ReligiousPersonFormation AS f INNER JOIN dbo.ReligiousPerson AS r ON r.Id = f.PersonId WHERE r.LastName LIKE N'Zzplan%') AS FormationRows,
       (SELECT COUNT(1) FROM dbo.CongregationMember WHERE PresenceId = @p) AS MembersOfMeasuredPresence;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SET STATISTICS PROFILE ON;
PRINT '=== Q1 formation list, default sort (expected: seek on IX_CongregationMember_List (PresenceId, MemberStatus IN (1, 2)), PK seeks on ReligiousPerson, one TOP 1 per member on ReligiousPersonFormation)';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p;
PRINT '=== Q2 formation list, stage filter 15, sort since descending';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @FormationStageId = 15, @SortBy = N'since', @SortDescending = 1;
PRINT '=== Q3 formation list, name search';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @Search = N'Zzplan0005';
PRINT '=== Q4 member history (expected: PK seek on the member, IX_ReligiousPersonFormation_PersonId seek, 3 rows)';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 2, @DioceseId = @d, @CongregationType = 1, @Id = @m;
PRINT '=== Q5 stage options (expected: PK scan of the 17-row lookup)';
EXEC dbo.usp_CongregationFormation_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1;
SET STATISTICS PROFILE OFF;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
GO
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC3 Plan%') AS LeftoverDioceses, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzplan%') AS LeftoverPeople,
       (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZP3%') AS LeftoverMasters;
GO

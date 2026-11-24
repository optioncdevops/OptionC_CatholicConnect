-- Plan check of the list and option actions of scripts 472 to 476 at volume (backend-api-standards 0.28): 10 fictional dioceses, each with 10,000 religious men (100,000 people),
-- 100 presences of men's congregations and 100 members per presence (100,000 dbo.CongregationMember rows). The measured presence has 100 members; its diocese has 10,000 people,
-- 10,000 members and 100 presences. Everything is inside ONE transaction that is rolled back.
-- Each call runs with SET STATISTICS PROFILE / IO / TIME ON; read the PhysicalOp column for Table Scan, Clustered Index Scan or Key Lookup on dbo.CongregationMember and
-- dbo.ReligiousPerson and the logical reads and elapsed time per call. The expected plan of each call is in its PRINT line; the measured result is recorded in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-471-member.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
DECLARE @k int = 1, @id int;
WHILE @k <= 10
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (CONCAT(N'ZZ RC2 Plan Diocese ', @k)); SET @id = SCOPE_IDENTITY();
    INSERT INTO @dio VALUES (@k, @id);
    SET @k += 1;
END

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) SELECT 1, CONCAT(N'ZZP2 Congregation ', RIGHT(CONCAT(N'000', i), 3)), 1, 1 FROM n;

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId)
SELECT d.Id, c.Id FROM @dio AS d CROSS JOIN dbo.Congregation AS c WHERE c.Name LIKE N'ZZP2 Congregation %';

;WITH n AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8, d.Id, CONCAT(N'First', n.i), CONCAT(N'Zzplan', RIGHT(CONCAT(N'00000', n.i), 5)), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc2.plan.', d.k, N'.', n.i, N'@example.org'),
       N'Line', N'Town', N'00001', @country
FROM @dio AS d CROSS JOIN n;

-- 100 members per presence: person number i of a diocese joins presence ((i - 1) / 100) + 1 of that diocese
;WITH pr AS (SELECT p.Id, p.DioceseId, ROW_NUMBER() OVER (PARTITION BY p.DioceseId ORDER BY p.Id) AS pn
             FROM dbo.CongregationPresence AS p INNER JOIN @dio AS d ON d.Id = p.DioceseId),
      rp AS (SELECT r.Id, r.DioceseId, ROW_NUMBER() OVER (PARTITION BY r.DioceseId ORDER BY r.Id) AS rn
             FROM dbo.ReligiousPerson AS r INNER JOIN @dio AS d ON d.Id = r.DioceseId)
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus)
SELECT pr.Id, rp.Id, DATEADD(day, rp.rn, '1990-01-01'), 1 + rp.rn % 5
FROM rp INNER JOIN pr ON pr.DioceseId = rp.DioceseId AND pr.pn = (rp.rn - 1) / 100 + 1;

UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.ReligiousPerson;
UPDATE STATISTICS dbo.CongregationPresence;

DECLARE @d int = (SELECT Id FROM @dio WHERE k = 1);
DECLARE @p int = (SELECT MIN(Id) FROM dbo.CongregationPresence WHERE DioceseId = @d);
SELECT (SELECT COUNT(1) FROM dbo.CongregationMember) AS Members, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzplan%') AS People,
       (SELECT COUNT(1) FROM dbo.CongregationMember WHERE PresenceId = @p) AS MembersOfMeasuredPresence;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SET STATISTICS PROFILE ON;
PRINT '=== Q1 member list, default sort (expected: seek on IX_CongregationMember_List, 100 rows, PK seeks on ReligiousPerson)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p;
PRINT '=== Q2 member list, status filter and sort entryDate descending (expected: seek on IX_CongregationMember_List (PresenceId, MemberStatus))';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @MemberStatus = 2, @SortBy = N'entryDate', @SortDescending = 1;
PRINT '=== Q3 member list, name search (expected: seek on the presence, filter of 100 rows)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @Search = N'Zzplan0005';
PRINT '=== Q4 person options, search (expected: diocese seek on dbo.ReligiousPerson, one UX_CongregationMember_PersonKey seek per candidate, TOP 20)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @Search = N'Zzplan09', @PageSize = 20;
PRINT '=== Q5 religious men list with the Congregation column (expected: version 1 plan plus one IX_CongregationMember_ReligiousPersonId seek per page row)';
EXEC dbo.usp_ReligiousPerson_Manage @ActionId = 5, @DioceseId = @d, @PersonType = 8;
PRINT '=== Q6 presence list with MemberCount, 100 presences (expected: one IX_CongregationMember_List seek per page row)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1;
PRINT '=== Q7 presence delete refused with members (expected: IX_CongregationMember_List seek, -4)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @p, @UpdatedBy = 1;
PRINT '=== Q8 pastors list with the Congregation column (expected: version 1 plan plus one IX_CongregationMember_UserId seek per page row)';
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d;
SET STATISTICS PROFILE OFF;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
GO
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC2 Plan%') AS LeftoverDioceses, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzplan%') AS LeftoverPeople,
       (SELECT COUNT(1) FROM dbo.CongregationMember) AS Members;
GO

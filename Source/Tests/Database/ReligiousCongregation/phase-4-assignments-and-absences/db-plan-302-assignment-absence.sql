-- Plan check of the RC4 procedures (scripts 303 to 306) at volume (backend-api-standards 0.28): 10 fictional dioceses, each with 10,000 religious men (100,000 people),
-- 100 presences of men's congregations, 100 members per presence (100,000 dbo.CongregationMember rows), 10 houses per presence (10,000 houses), per member one current
-- residence and one parish ministry (200,000 dbo.CongregationAssignment rows; every 10th ministry temporary) and two absences (200,000 dbo.CongregationAbsence rows: one
-- returned, every 5th member away now, the others planned). The measured presence has 100 members.
-- Everything is inside ONE transaction that is rolled back.
-- Each call runs with SET STATISTICS PROFILE / IO / TIME ON; read the PhysicalOp column for Table Scan, Clustered Index Scan or Key Lookup on dbo.CongregationAssignment,
-- dbo.CongregationAbsence and dbo.CongregationMember and the logical reads per call. The expected plan of each call is in its PRINT line; the measured result is in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-302-assignment-absence.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
DECLARE @k int = 1, @id int;
WHILE @k <= 10
BEGIN
    INSERT INTO dbo.Diocese (Name, CountryId) VALUES (CONCAT(N'ZZ RC4 Plan Diocese ', @k), @country); SET @id = SCOPE_IDENTITY();
    INSERT INTO @dio VALUES (@k, @id);
    SET @k += 1;
END

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) SELECT 1, CONCAT(N'ZZP4 Congregation ', RIGHT(CONCAT(N'000', i), 3)), 1, 1 FROM n;

INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId)
SELECT d.Id, c.Id FROM @dio AS d CROSS JOIN dbo.Congregation AS c WHERE c.Name LIKE N'ZZP4 Congregation %';

;WITH n AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8, d.Id, CONCAT(N'First', n.i), CONCAT(N'Zzpfour', RIGHT(CONCAT(N'00000', n.i), 5)), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc4.plan.', d.k, N'.', n.i, N'@example.org'),
       N'Line', N'Town', N'00001', @country
FROM @dio AS d CROSS JOIN n;

;WITH pr AS (SELECT p.Id, p.DioceseId, ROW_NUMBER() OVER (PARTITION BY p.DioceseId ORDER BY p.Id) AS pn
             FROM dbo.CongregationPresence AS p INNER JOIN @dio AS d ON d.Id = p.DioceseId),
      rp AS (SELECT r.Id, r.DioceseId, ROW_NUMBER() OVER (PARTITION BY r.DioceseId ORDER BY r.Id) AS rn
             FROM dbo.ReligiousPerson AS r INNER JOIN @dio AS d ON d.Id = r.DioceseId)
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, EntryDate, MemberStatus)
SELECT pr.Id, rp.Id, DATEADD(day, rp.rn, '1990-01-01'), 1 + rp.rn % 5
FROM rp INNER JOIN pr ON pr.DioceseId = rp.DioceseId AND pr.pn = (rp.rn - 1) / 100 + 1;

DECLARE @t date = CAST(GETDATE() AS date);
;WITH h AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, City)
SELECT p.Id, CONCAT(N'House ', h.i), 1, N'Town' FROM dbo.CongregationPresence AS p INNER JOIN @dio AS d ON d.Id = p.DioceseId CROSS JOIN h;

DECLARE @parish TABLE (DioceseId int PRIMARY KEY, ParishId int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
OUTPUT inserted.DioceseId, inserted.Id INTO @parish
SELECT d.Id, CONCAT(N'ZZP4', d.k), CONCAT(N'ZZ RC4 Plan Parish ', d.k), N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000' FROM @dio AS d;

;WITH mh AS (SELECT m.Id AS MemberId, m.PresenceId, ROW_NUMBER() OVER (PARTITION BY m.PresenceId ORDER BY m.Id) AS rn
             FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId INNER JOIN @dio AS d ON d.Id = p.DioceseId),
      hh AS (SELECT h.Id AS HouseId, h.PresenceId, ROW_NUMBER() OVER (PARTITION BY h.PresenceId ORDER BY h.Id) AS hn
             FROM dbo.CongregationHouse AS h INNER JOIN dbo.CongregationPresence AS p ON p.Id = h.PresenceId INNER JOIN @dio AS d ON d.Id = p.DioceseId)
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, HouseId, RoleId, StartDate)
SELECT mh.MemberId, 1, hh.HouseId, CASE WHEN mh.rn % 10 = 1 THEN 1 ELSE 7 END, DATEADD(day, mh.rn, '2015-01-01')
FROM mh INNER JOIN hh ON hh.PresenceId = mh.PresenceId AND hh.hn = (mh.rn - 1) % 10 + 1;

INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, IsTemporary, ExpectedEndDate, StartDate)
SELECT m.Id, 4, pa.ParishId, 12, CASE WHEN m.Id % 10 = 0 THEN 1 ELSE 0 END, CASE WHEN m.Id % 10 = 0 THEN DATEADD(day, m.Id % 60 - 20, @t) END, '2016-01-01'
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId INNER JOIN @parish AS pa ON pa.DioceseId = p.DioceseId;

INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate, ReturnDate)
SELECT m.Id, 1 + m.Id % 8, @country, N'City', '2018-01-01', '2018-06-01', '2018-06-01'
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId INNER JOIN @dio AS d ON d.Id = p.DioceseId;
INSERT INTO dbo.CongregationAbsence (MemberId, AbsencePurposeId, CountryId, City, StartDate, ExpectedReturnDate)
SELECT m.Id, 2, @country, N'Away City', CASE WHEN m.Id % 5 = 0 THEN DATEADD(day, -10, @t) ELSE DATEADD(day, 30, @t) END, DATEADD(day, 60, @t)
FROM dbo.CongregationMember AS m INNER JOIN dbo.CongregationPresence AS p ON p.Id = m.PresenceId INNER JOIN @dio AS d ON d.Id = p.DioceseId;

UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.CongregationHouse;
UPDATE STATISTICS dbo.CongregationAssignment;
UPDATE STATISTICS dbo.CongregationAbsence;

DECLARE @d int = (SELECT Id FROM @dio WHERE k = 1);
DECLARE @p int = (SELECT MIN(Id) FROM dbo.CongregationPresence WHERE DioceseId = @d);
DECLARE @m int = (SELECT MIN(Id) FROM dbo.CongregationMember WHERE PresenceId = @p);
DECLARE @h int = (SELECT MIN(Id) FROM dbo.CongregationHouse WHERE PresenceId = @p);
DECLARE @a int = (SELECT MIN(Id) FROM dbo.CongregationAssignment WHERE MemberId = @m);
SELECT (SELECT COUNT(1) FROM dbo.CongregationMember) AS Members, (SELECT COUNT(1) FROM dbo.CongregationAssignment) AS Assignments,
       (SELECT COUNT(1) FROM dbo.CongregationAbsence) AS Absences, (SELECT COUNT(1) FROM dbo.CongregationHouse) AS Houses,
       (SELECT COUNT(1) FROM dbo.CongregationMember WHERE PresenceId = @p) AS MembersOfMeasuredPresence;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SET STATISTICS PROFILE ON;
PRINT '=== Q1 assignment list of a presence, default sort (expected: seek on IX_CongregationMember_List, IX_CongregationAssignment_MemberId seek per member, PK seeks)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p;
PRINT '=== Q2 assignment list of a presence, Ending In 30 Days, sort expectedEndDate';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @Status = 2, @SortBy = N'expectedEndDate';
PRINT '=== Q3 assignment list of a member (expected: PK seek on the member, IX_CongregationAssignment_MemberId seek)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @MemberId = @m;
PRINT '=== Q4 assignment get (expected: PK seeks)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @Id = @a;
PRINT '=== Q5 target options kind 4, search (expected: seek on the parishes of the diocese)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @AssignmentKind = 4, @PresenceId = @p, @Search = N'ZZ RC4', @PageSize = 20;
PRINT '=== Q6 absence list of a presence, Away Now (expected: seek on IX_CongregationMember_List, IX_CongregationAbsence_MemberId seek per member)';
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @Status = 2;
PRINT '=== Q7 absence insert (overlap check: IX_CongregationAbsence_MemberId seek)';
EXEC dbo.usp_CongregationAbsence_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @m, @AbsencePurposeId = 1, @CountryId = @country, @City = N'X',
    @StartDate = '2010-01-01', @ReturnDate = '2010-02-01';
PRINT '=== Q8 member list v4 with the House filter (expected: IX_CongregationMember_List seek, UX_CongregationAssignment_CurrentResidence seek, IX_CongregationAbsence_Open seek)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @HouseId = @h;
PRINT '=== Q9 house list v2 (expected: IX_CongregationAssignment_HouseId seeks for the residents and the local superior)';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p;
PRINT '=== Q10 house delete refusal (expected: IX_CongregationAssignment_HouseId seek)';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @h, @UpdatedBy = 1;
PRINT '=== Q11 presence list v4 with AwayNowCount (expected: per page row a seek on IX_CongregationMember_List and IX_CongregationAbsence_Open)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1;
PRINT '=== Q12 member unlink v4 (expected: PK seek, IX_CongregationAssignment_MemberId seek for the open assignments)';
EXEC dbo.usp_CongregationMember_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @m, @UpdatedBy = 1;
SET STATISTICS PROFILE OFF;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
GO
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC4 Plan%') AS LeftoverDioceses, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzpfour%') AS LeftoverPeople,
       (SELECT COUNT(1) FROM dbo.CongregationAssignment) AS Assignments, (SELECT COUNT(1) FROM dbo.CongregationAbsence) AS Absences;
GO

-- Plan check of the RC5 procedures (scripts 331 to 334) at volume (backend-api-standards 0.28): 10 fictional dioceses, each with 100 parishes (one parish institution each),
-- 100 presences of men's congregations (1,000 presences), 10 houses per presence (10,000, each located in a parish), 100 works per presence (100,000
-- dbo.CongregationWork rows, each located in a parish), 5 parish links per presence (5,000), 10,000 religious men per diocese as members (100,000), and per member one
-- current kind 4 assignment to a parish and one current kind 2 assignment to a work of the presence (200,000 dbo.CongregationAssignment rows; every 10th member also a
-- kind 3 to an institution). The measured parish has about 1,000 works, 100 houses, 50 links and about 3,000 religious serving; the measured presence 100 works.
-- Everything is inside ONE transaction that is rolled back.
-- Each call runs with SET STATISTICS PROFILE / IO / TIME ON; read the PhysicalOp column for Table Scan, Clustered Index Scan or Key Lookup on the congregation tables and the
-- logical reads per call. The expected plan of each call is in its PRINT line; the measured result is in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-330-work-parish-view.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @desig int = (SELECT TOP (1) Id FROM dbo.Designation ORDER BY Id);
DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
DECLARE @k int = 1, @id int;
WHILE @k <= 10
BEGIN
    INSERT INTO dbo.Diocese (Name, CountryId) VALUES (CONCAT(N'ZZ RC5 Plan Diocese ', @k), @country); SET @id = SCOPE_IDENTITY();
    INSERT INTO @dio VALUES (@k, @id);
    SET @k += 1;
END

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
SELECT d.Id, CONCAT(N'Z5', d.k, N'-', n.i), CONCAT(N'ZZ RC5 Plan Parish ', d.k, N'-', RIGHT(CONCAT(N'00', n.i), 3)), N'Patron', '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country,
       N'0000000000'
FROM @dio AS d CROSS JOIN n;
DECLARE @par TABLE (DioceseId int, Id int, pn int, PRIMARY KEY (DioceseId, pn));
INSERT INTO @par SELECT p.DioceseId, p.Id, ROW_NUMBER() OVER (PARTITION BY p.DioceseId ORDER BY p.Id) FROM dbo.Parish AS p INNER JOIN @dio AS d ON d.Id = p.DioceseId;
INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email)
SELECT p.Id, CONCAT(N'Z5I', p.Id), CONCAT(N'ZZ RC5 Plan School ', p.Id), 1, '2000-01-01', '2000-01-01', N'Line', N'Town', N'00001', @country, N'0000000000', CONCAT(N'zz.rc5.plan.', p.Id, N'@example.org')
FROM @par AS p;

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) SELECT 1, CONCAT(N'ZZP5 Congregation ', RIGHT(CONCAT(N'000', i), 3)), 1, 1 FROM n;
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId)
SELECT d.Id, c.Id FROM @dio AS d CROSS JOIN dbo.Congregation AS c WHERE c.Name LIKE N'ZZP5 Congregation %';
DECLARE @pre TABLE (Id int PRIMARY KEY, DioceseId int, pn int);
INSERT INTO @pre SELECT p.Id, p.DioceseId, ROW_NUMBER() OVER (PARTITION BY p.DioceseId ORDER BY p.Id) FROM dbo.CongregationPresence AS p INNER JOIN @dio AS d ON d.Id = p.DioceseId;

;WITH h AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, ParishId, City)
SELECT p.Id, CONCAT(N'House ', h.i), 1, pa.Id, N'Town' FROM @pre AS p CROSS JOIN h INNER JOIN @par AS pa ON pa.DioceseId = p.DioceseId AND pa.pn = (p.pn + h.i * 7) % 100 + 1;
;WITH w AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationWork (PresenceId, WorkTypeId, Name, ParishId, City, StartedOn)
SELECT p.Id, 1 + w.i % 11, CONCAT(N'Work ', RIGHT(CONCAT(N'00', w.i), 3), N' of ', p.Id), pa.Id, N'Town', '2000-01-01'
FROM @pre AS p CROSS JOIN w INNER JOIN @par AS pa ON pa.DioceseId = p.DioceseId AND pa.pn = (p.pn + w.i) % 100 + 1;
;WITH l AS (SELECT TOP (5) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn)
SELECT p.Id, pa.Id, 1, '2010-01-01' FROM @pre AS p CROSS JOIN l INNER JOIN @par AS pa ON pa.DioceseId = p.DioceseId AND pa.pn = (p.pn + l.i * 13) % 100 + 1;

;WITH n AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.ReligiousPerson (RoleId, DioceseId, FirstName, LastName, DateOfBirth, DesignationId, Mobile, Email, AddressLine1, City, ZipCode, CountryId)
SELECT 8, d.Id, CONCAT(N'First', n.i), CONCAT(N'Zzpfive', RIGHT(CONCAT(N'00000', n.i), 5)), '1970-01-01', @desig, N'0000000000', CONCAT(N'zz.rc5.plan.', d.k, N'.', n.i, N'@example.org'),
       N'Line', N'Town', N'00001', @country
FROM @dio AS d CROSS JOIN n;
;WITH rp AS (SELECT r.Id, r.DioceseId, ROW_NUMBER() OVER (PARTITION BY r.DioceseId ORDER BY r.Id) AS rn
             FROM dbo.ReligiousPerson AS r INNER JOIN @dio AS d ON d.Id = r.DioceseId)
INSERT INTO dbo.CongregationMember (PresenceId, ReligiousPersonId, MemberStatus)
SELECT p.Id, rp.Id, 1 FROM rp INNER JOIN @pre AS p ON p.DioceseId = rp.DioceseId AND p.pn = (rp.rn - 1) / 100 + 1;

DECLARE @t date = CAST(GETDATE() AS date);
;WITH mm AS (SELECT m.Id, m.PresenceId, p.DioceseId, p.pn, ROW_NUMBER() OVER (PARTITION BY m.PresenceId ORDER BY m.Id) AS rn
             FROM dbo.CongregationMember AS m INNER JOIN @pre AS p ON p.Id = m.PresenceId)
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishId, RoleId, IsTemporary, ExpectedEndDate, StartDate)
SELECT mm.Id, 4, pa.Id, 9, CASE WHEN mm.rn % 10 = 0 THEN 1 ELSE 0 END, CASE WHEN mm.rn % 10 = 0 THEN DATEADD(day, mm.rn - 50, @t) END, '2016-01-01'
FROM mm INNER JOIN @par AS pa ON pa.DioceseId = mm.DioceseId AND pa.pn = (mm.pn + mm.rn) % 100 + 1;
;WITH mm AS (SELECT m.Id, m.PresenceId, ROW_NUMBER() OVER (PARTITION BY m.PresenceId ORDER BY m.Id) AS rn
             FROM dbo.CongregationMember AS m INNER JOIN @pre AS p ON p.Id = m.PresenceId),
      ww AS (SELECT w.Id, w.PresenceId, ROW_NUMBER() OVER (PARTITION BY w.PresenceId ORDER BY w.Id) AS wn
             FROM dbo.CongregationWork AS w INNER JOIN @pre AS p ON p.Id = w.PresenceId)
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, WorkId, RoleId, StartDate)
SELECT mm.Id, 2, ww.Id, CASE WHEN mm.rn % 50 = 1 THEN 11 ELSE 12 END, '2017-01-01' FROM mm INNER JOIN ww ON ww.PresenceId = mm.PresenceId AND ww.wn = mm.rn;
;WITH mm AS (SELECT m.Id, p.DioceseId, p.pn, ROW_NUMBER() OVER (PARTITION BY m.PresenceId ORDER BY m.Id) AS rn
             FROM dbo.CongregationMember AS m INNER JOIN @pre AS p ON p.Id = m.PresenceId)
INSERT INTO dbo.CongregationAssignment (MemberId, AssignmentKind, ParishInstitutionId, RoleId, StartDate)
SELECT mm.Id, 3, i.Id, 12, '2018-01-01' FROM mm INNER JOIN @par AS pa ON pa.DioceseId = mm.DioceseId AND pa.pn = (mm.pn + mm.rn * 3) % 100 + 1
INNER JOIN Parish.Institution AS i ON i.ParishId = pa.Id WHERE mm.rn % 10 = 0;

UPDATE STATISTICS dbo.CongregationWork;
UPDATE STATISTICS dbo.CongregationHouse;
UPDATE STATISTICS dbo.CongregationParish;
UPDATE STATISTICS dbo.CongregationMember;
UPDATE STATISTICS dbo.CongregationAssignment;
UPDATE STATISTICS Parish.Institution;

DECLARE @d int = (SELECT Id FROM @dio WHERE k = 1);
DECLARE @p int = (SELECT Id FROM @pre WHERE DioceseId = @d AND pn = 1);
DECLARE @pa int = (SELECT Id FROM @par WHERE DioceseId = @d AND pn = 2);
DECLARE @w int = (SELECT MIN(Id) FROM dbo.CongregationWork WHERE PresenceId = @p);
DECLARE @m int = (SELECT MIN(Id) FROM dbo.CongregationMember WHERE PresenceId = @p);
DECLARE @rel int = (SELECT TOP (1) PresenceId FROM dbo.CongregationWork WHERE ParishId = @pa ORDER BY Id);
SELECT (SELECT COUNT(1) FROM dbo.CongregationWork) AS Works, (SELECT COUNT(1) FROM dbo.CongregationAssignment) AS Assignments, (SELECT COUNT(1) FROM dbo.CongregationHouse) AS Houses,
       (SELECT COUNT(1) FROM dbo.CongregationParish) AS ParishLinks, (SELECT COUNT(1) FROM dbo.CongregationMember) AS Members,
       (SELECT COUNT(1) FROM dbo.CongregationWork WHERE ParishId = @pa) AS WorksInParish,
       (SELECT COUNT(1) FROM dbo.CongregationAssignment WHERE ParishId = @pa AND EndDate IS NULL) AS Kind4InParish;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SET STATISTICS PROFILE ON;
PRINT '=== Q1 work list of a presence (expected: seek on UX_CongregationWork_PresenceId_Name; head per page row by IX_CongregationAssignment_WorkId)';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p;
PRINT '=== Q2 work list sorted by parish, type filter';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 5, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @WorkTypeId = 2, @SortBy = N'parish';
PRINT '=== Q3 work get (expected: PK seeks, IX_CongregationAssignment_WorkId for the head)';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 4, @DioceseId = @d, @CongregationType = 1, @Id = @w;
PRINT '=== Q4 work options of the diocese, search (expected: the presences of the diocese, seek on UX_CongregationWork_PresenceId_Name per presence)';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PageSize = 20, @Search = N'Work 05';
PRINT '=== Q5 assignment target options kind 2 (the same as Q4)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 7, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @AssignmentKind = 2, @PageSize = 20, @Search = N'Work 05';
PRINT '=== Q6 work delete refusal (expected: IX_CongregationAssignment_WorkId seek)';
EXEC dbo.usp_CongregationWork_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @w, @UpdatedBy = 1;
PRINT '=== Q7 assignment list v3 of a presence, place sort (kind 2 names looked up per row)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 6, @DioceseId = @d, @CongregationType = 1, @PresenceId = @p, @SortBy = N'place';
PRINT '=== Q8 assignment insert kind 2 (expected: PK seeks on the work and the presence)';
EXEC dbo.usp_CongregationAssignment_Manage @ActionId = 1, @DioceseId = @d, @CongregationType = 1, @MemberId = @m, @AssignmentKind = 2, @WorkId = @w, @RoleId = 13, @StartDate = '2020-01-01', @CreatedBy = 1;
PRINT '=== Q9 Parish view 1: congregations of a parish (expected: seeks on IX_CongregationParish_ParishId, IX_CongregationHouse_ParishId, IX_CongregationWork_ParishId; serving by IX_CongregationAssignment_ParishId / _ParishInstitutionId / _WorkId)';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 1, @DioceseId = @d, @ParishId = @pa;
PRINT '=== Q10 Parish view 2: religious serving in a parish, default sort';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa;
PRINT '=== Q11 Parish view 2 with a search';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 2, @DioceseId = @d, @ParishId = @pa, @Search = N'First1';
PRINT '=== Q12 Parish view 3: one related congregation';
EXEC dbo.usp_CongregationParishView_Get @ActionId = 3, @DioceseId = @d, @ParishId = @pa, @Id = @rel;
PRINT '=== Q13 presence delete v5 refusal (houses first; the works check is a seek on UX_CongregationWork_PresenceId_Name)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d, @CongregationType = 1, @Id = @p, @UpdatedBy = 1;
SET STATISTICS PROFILE OFF;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
GO
SELECT (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC5 Plan%') AS LeftoverDioceses, (SELECT COUNT(1) FROM dbo.ReligiousPerson WHERE LastName LIKE N'Zzpfive%') AS LeftoverPeople,
       (SELECT COUNT(1) FROM dbo.CongregationWork) AS Works, (SELECT COUNT(1) FROM dbo.CongregationAssignment) AS Assignments;
GO

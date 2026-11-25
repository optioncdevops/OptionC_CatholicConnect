-- Plan check of the list, option and refusal actions of scripts 468 and 469 at volume (backend-api-standards 0.28): 20 fictional dioceses of 100 parishes and 500 presences
-- each (10,000 presences over 500 masters), 10 houses, 10 parish links and 10 documents per presence: 100,000 houses, 100,000 parish links, 100,000 documents. The measured
-- presence has a realistic 10 of each; its diocese has 500 presences, 5,000 houses, 5,000 links and 5,000 documents. Everything is inside ONE transaction that is rolled back.
-- Each call runs with SET STATISTICS PROFILE / IO / TIME ON; read the PhysicalOp column for Table Scan, Clustered Index Scan or Key Lookup on the dbo.Congregation* tables and the
-- logical reads and elapsed time per call. The expected plan of each call is in its PRINT line; the measured result is recorded in TEST.md.
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-467-house-parish-document.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @dio TABLE (k int PRIMARY KEY, Id int);
DECLARE @k int = 1, @id int;
WHILE @k <= 20
BEGIN
    INSERT INTO dbo.Diocese (Name) VALUES (CONCAT(N'ZZ RC1 Plan Diocese ', @k)); SET @id = SCOPE_IDENTITY();
    INSERT INTO @dio VALUES (@k, @id);
    SET @k += 1;
END

;WITH n AS (SELECT TOP (500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Congregation (CongregationType, Name, CanonicalRight, InstituteForm) SELECT 1, CONCAT(N'ZZP1 Congregation ', RIGHT(CONCAT(N'0000', i), 4)), 1, 1 FROM n;
DECLARE @minC int = (SELECT MIN(Id) FROM dbo.Congregation WHERE Name LIKE N'ZZP1 Congregation %');

;WITH n AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
SELECT d.Id, CONCAT(N'ZZP1-', i), CONCAT(N'ZZP1 Parish ', RIGHT(CONCAT(N'000', i), 3)), N'Patron', '2000-01-01', '2000-01-01', N'Line', N'City', N'00000', @country, N'0000000000'
FROM n CROSS JOIN @dio AS d;

;WITH n AS (SELECT TOP (500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ArrivedOn) SELECT d.Id, @minC + i - 1, '2000-01-01' FROM n CROSS JOIN @dio AS d;

;WITH n AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationHouse (PresenceId, Name, HouseTypeId, ParishId, City, EstablishedOn, IsActive)
SELECT p.Id, CONCAT(N'ZZP1 House ', RIGHT(CONCAT(N'00', n.i), 2)), 1 + n.i % 9, pa.Id, N'City', DATEADD(YEAR, -n.i, '2020-01-01'), CASE WHEN n.i % 5 = 0 THEN 0 ELSE 1 END
FROM dbo.CongregationPresence AS p
INNER JOIN @dio AS d ON d.Id = p.DioceseId
CROSS JOIN n
CROSS APPLY (SELECT Id FROM dbo.Parish AS x WHERE x.DioceseId = p.DioceseId AND x.Code = CONCAT(N'ZZP1-', n.i * 7 % 100 + 1)) AS pa;

;WITH n AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationParish (PresenceId, ParishId, LinkKind, StartedOn, EndedOn)
SELECT p.Id, pa.Id, 1, '2005-01-01', CASE WHEN n.i % 4 = 0 THEN '2010-01-01' END
FROM dbo.CongregationPresence AS p
INNER JOIN @dio AS d ON d.Id = p.DioceseId
CROSS JOIN n
CROSS APPLY (SELECT Id FROM dbo.Parish AS x WHERE x.DioceseId = p.DioceseId AND x.Code = CONCAT(N'ZZP1-', (p.CongregationId - @minC + n.i * 10) % 100 + 1)) AS pa;

;WITH n AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationDocument (PresenceId, DocumentTypeId, Title, DocumentDate, FileName, OriginalFileName, ContentType, SizeBytes)
SELECT p.Id, 1 + n.i % 5, CONCAT(N'ZZP1 Document ', RIGHT(CONCAT(N'00', n.i), 2)), DATEADD(DAY, -n.i, '2020-01-01'), CONCAT(NEWID(), N'.pdf'), N'file.pdf', N'application/pdf', 1000
FROM dbo.CongregationPresence AS p
INNER JOIN @dio AS d ON d.Id = p.DioceseId
CROSS JOIN n;

UPDATE STATISTICS dbo.CongregationPresence;
UPDATE STATISTICS dbo.CongregationHouse;
UPDATE STATISTICS dbo.CongregationParish;
UPDATE STATISTICS dbo.CongregationDocument;
UPDATE STATISTICS dbo.Parish;

DECLARE @d1 int = (SELECT Id FROM @dio WHERE k = 1);
DECLARE @pR int = (SELECT Id FROM dbo.CongregationPresence WHERE DioceseId = @d1 AND CongregationId = @minC + 249);
SELECT (SELECT COUNT(1) FROM dbo.CongregationHouse) AS Houses, (SELECT COUNT(1) FROM dbo.CongregationParish) AS ParishLinks, (SELECT COUNT(1) FROM dbo.CongregationDocument) AS Documents,
       (SELECT COUNT(1) FROM dbo.CongregationPresence) AS Presences, (SELECT COUNT(1) FROM dbo.CongregationHouse WHERE PresenceId = @pR) AS HousesOfMeasuredPresence;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SET STATISTICS PROFILE ON;
PRINT '=== Q1 house list of one presence, default sort (expected: seek on UX_CongregationHouse_PresenceId_Name, ordered, no sort)';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @pR, @PageNumber = 1, @PageSize = 10;
PRINT '=== Q2 house list, search prefix "ZZP1 House 0" (expected: seek on UX_CongregationHouse_PresenceId_Name with the prefix)';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @pR, @Search = N'ZZP1 House 0', @PageNumber = 1, @PageSize = 10;
PRINT '=== Q3 house list, sort parish (expected: seek on the presence, a sort of its 10 rows, clustered seeks on dbo.Parish)';
EXEC dbo.usp_CongregationHouse_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @pR, @SortBy = N'parish', @PageNumber = 1, @PageSize = 10;
PRINT '=== Q4 parish links of one presence, current (expected: seek on IX_CongregationParish_PresenceId, clustered seeks on dbo.Parish)';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @pR, @Status = 1, @PageNumber = 1, @PageSize = 10;
PRINT '=== Q5 parish options, diocese of 100 parishes, search "ZZP1 Parish 0", with the presence (expected: seek on the diocese, anti-semi join on UX_CongregationParish_Open)';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @pR, @Search = N'ZZP1 Parish 0', @PageSize = 20;
PRINT '=== Q5b parish options without a presence (house form)';
EXEC dbo.usp_CongregationParish_Manage @ActionId = 6, @DioceseId = @d1, @CongregationType = 1, @Search = N'ZZP1 Parish 0', @PageSize = 20;
PRINT '=== Q6 documents of one presence, default sort (expected: seek on IX_CongregationDocument_PresenceId)';
EXEC dbo.usp_CongregationDocument_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @PresenceId = @pR, @PageNumber = 1, @PageSize = 10;
PRINT '=== Q7 presence list of a diocese of 500 presences with HouseCount, page of 10 (expected: the RC0 plan plus one seek per page row on UX_CongregationHouse_PresenceId_Name)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PageNumber = 1, @PageSize = 10;
PRINT '=== Q8 presence get with the counts (expected: seeks on the three child indexes)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 4, @DioceseId = @d1, @CongregationType = 1, @Id = @pR;
PRINT '=== Q9 presence delete refused (-4) (expected: one seek on UX_CongregationHouse_PresenceId_Name, then the scope seek)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 3, @DioceseId = @d1, @CongregationType = 1, @Id = @pR, @UpdatedBy = 1;
SET STATISTICS PROFILE OFF;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZP1%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC1 Plan%') AS LeftoverDioceses,
       (SELECT COUNT(1) FROM dbo.Parish WHERE Name LIKE N'ZZP1%') AS LeftoverParishes, (SELECT COUNT(1) FROM dbo.CongregationHouse) AS Houses;
GO

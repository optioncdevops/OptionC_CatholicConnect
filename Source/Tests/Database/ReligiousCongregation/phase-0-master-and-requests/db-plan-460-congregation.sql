-- Plan check of the list and option actions of scripts 461, 462 and 465 at volume (backend-api-standards 0.28): 100,000 masters (50,000 men, 50,000 women), 100,000 presences
-- (25,000 in each of four fictional dioceses), 100,000 requests and 20,000 provinces, all inside ONE transaction that is rolled back.
-- Each call runs with SET STATISTICS PROFILE / IO / TIME ON; read the PhysicalOp column for Table Scan, Clustered Index Scan or Key Lookup on the dbo.Congregation* tables and the
-- logical reads and elapsed time per call. The expected plan of each call is in its PRINT line; the measured result is recorded in TEST.md (T17).
-- Run: sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-460-congregation.sql   (the password only through SQLCMDPASSWORD, never in a file)
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d1 int, @d2 int, @d3 int, @d4 int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Plan Diocese 1'); SET @d1 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Plan Diocese 2'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Plan Diocese 3'); SET @d3 = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Plan Diocese 4'); SET @d4 = SCOPE_IDENTITY();

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsClerical, IsActive)
SELECT CASE WHEN i % 2 = 0 THEN 1 ELSE 2 END, CONCAT(N'ZZP Congregation ', RIGHT(CONCAT(N'000000', i), 6)), CONCAT(N'Z', i % 9973), 1, 1 + i % 2, CASE WHEN i % 2 = 0 THEN 1 END, 1
FROM n;

DECLARE @minC int = (SELECT MIN(Id) FROM dbo.Congregation WHERE Name LIKE N'ZZP Congregation %');
;WITH n AS (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.CongregationProvince (CongregationId, Name, City) SELECT @minC + i - 1, CONCAT(N'ZZP Province ', i), N'City' FROM n;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ArrivedOn, Status)
SELECT CASE (i - 1) / 25000 WHEN 0 THEN @d1 WHEN 1 THEN @d2 WHEN 2 THEN @d3 ELSE @d4 END, @minC + ((i - 1) % 25000) * 4 + (i - 1) / 25000, DATEADD(DAY, -(i % 3650), '2026-01-01'), 1
FROM n;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b),
     s AS (SELECT i, CAST(CASE WHEN i % 50 = 0 THEN 1 ELSE 2 + i % 3 END AS tinyint) AS Status FROM n)
INSERT INTO dbo.CongregationRequest (DioceseId, CongregationType, Name, Status, CongregationId, ReviewNote, RequestedAt)
SELECT CASE i % 4 WHEN 0 THEN @d1 WHEN 1 THEN @d2 WHEN 2 THEN @d3 ELSE @d4 END, 1 + i % 2, CONCAT(N'ZZP Request ', i), Status,
       CASE WHEN Status = 2 THEN @minC END, CASE WHEN Status = 3 THEN N'No.' END, DATEADD(MINUTE, -i, '2026-11-01')
FROM s;

DECLARE @d5 int;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ RC0 Plan Diocese 5'); SET @d5 = SCOPE_IDENTITY();
;WITH n AS (SELECT TOP (300) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status) SELECT @d5, @minC + i * 2, 1 FROM n;

UPDATE STATISTICS dbo.Congregation;
UPDATE STATISTICS dbo.CongregationProvince;
UPDATE STATISTICS dbo.CongregationPresence;
UPDATE STATISTICS dbo.CongregationRequest;
SELECT (SELECT COUNT(1) FROM dbo.Congregation) AS Masters, (SELECT COUNT(1) FROM dbo.CongregationPresence) AS Presences, (SELECT COUNT(1) FROM dbo.CongregationRequest) AS Requests,
       (SELECT COUNT(1) FROM dbo.CongregationProvince) AS Provinces;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SET STATISTICS PROFILE ON;
PRINT '=== P1 master list, men, sort name, page 1 (expected: ordered seek on UX_Congregation_CongregationType_Name, no key lookup on the page read)';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @CongregationType = 1, @PageNumber = 1, @PageSize = 20;
PRINT '=== P2 master list, both types, search prefix "ZZP Congregation 0123", sort name (expected: seek on IX_Congregation_Name / IX_Congregation_Abbreviation)';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @Search = N'ZZP Congregation 0123', @PageNumber = 1, @PageSize = 20;
PRINT '=== P3 master list, men, sort abbreviation, page 100 (expected: covering index, no key lookup)';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @CongregationType = 1, @SortBy = N'abbreviation', @PageNumber = 100, @PageSize = 20;
PRINT '=== P4 master list, sort dioceses descending (expected: a sort of the filtered set with a seek per master on IX_CongregationPresence_CongregationId; the accepted rare sort)';
EXEC dbo.usp_Congregation_Manage @ActionId = 5, @CongregationType = 2, @SortBy = N'dioceses', @SortDescending = 1, @PageNumber = 1, @PageSize = 20;
PRINT '=== P5 master options, women, search "ZZP Congregation 00" (expected: TOP over an ordered seek)';
EXEC dbo.usp_Congregation_Manage @ActionId = 6, @CongregationType = 2, @Search = N'ZZP Congregation 00', @PageSize = 20;
PRINT '=== P6 province list of one congregation (expected: seek on UX_CongregationProvince_CongregationId_Name)';
EXEC dbo.usp_CongregationProvince_Manage @ActionId = 5, @CongregationId = @minC;
PRINT '=== P7 Acutis request list, pending, default sort (expected: seek on IX_CongregationRequest_Status_RequestedAt)';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 5, @Status = 1, @PageNumber = 1, @PageSize = 20;
PRINT '=== P8 Acutis request list, all statuses, default sort (pending first; expected: a sort of the live requests: the accepted Acutis default)';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 20;
PRINT '=== P9 diocese request list, diocese 1, men (expected: seek on IX_CongregationRequest_DioceseId_Status)';
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PageNumber = 1, @PageSize = 20;
PRINT '=== P10 presence list, diocese 1, men, sort name (expected: seek on IX_CongregationPresence_List, clustered seeks on dbo.Congregation, sort of the diocese''s rows)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d1, @CongregationType = 1, @PageNumber = 1, @PageSize = 20;
PRINT '=== P10b presence list, diocese 5 (a realistic 300 presences), men, sort name (expected: seek on IX_CongregationPresence_List, clustered seeks on dbo.Congregation)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 5, @DioceseId = @d5, @CongregationType = 1, @PageNumber = 1, @PageSize = 20;
PRINT '=== P11 presence master options, diocese 1, men, search "ZZP Congregation 09" (expected: ordered seek on UX_Congregation_CongregationType_Name with a seek on UX_CongregationPresence_DioceseId_CongregationId)';
EXEC dbo.usp_CongregationPresence_Manage @ActionId = 7, @DioceseId = @d1, @CongregationType = 1, @Search = N'ZZP Congregation 09', @PageSize = 20;
PRINT '=== P12 request get with similar names (expected: seek on UX_Congregation_CongregationType_Name)';
DECLARE @rq int = (SELECT TOP (1) Id FROM dbo.CongregationRequest WHERE Name LIKE N'ZZP Request %' AND Status = 1);
EXEC dbo.usp_CongregationRequest_Manage @ActionId = 6, @Id = @rq;
SET STATISTICS PROFILE OFF;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(1) FROM dbo.Congregation WHERE Name LIKE N'ZZP%') AS LeftoverMasters, (SELECT COUNT(1) FROM dbo.Diocese WHERE Name LIKE N'ZZ RC0 Plan%') AS LeftoverDioceses;
GO

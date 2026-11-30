-- Plan check of script 608 (dbo.usp_Institution_Manage): 100,000 institutions of one fictional diocese (kinds 1 and 4, every active type, names with "Saint" / "St." variants),
-- inserted in ONE transaction and rolled back. Prints the elapsed ms of each call (after one warm-up call of each action, so the compile is not counted) and, with STATISTICS IO,
-- the logical reads. Expected: the list and its count seek IX_Institution_List; the similar-name check seeks IX_Institution_DioceseId_NameKey; nothing is left behind.
-- Run after scripts 604 to 611: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-608-institution.sql (the password in SQLCMDPASSWORD).
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @country int = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id), @d int, @t0 datetime2(7), @mid int, @types int;
INSERT INTO dbo.Diocese (Name, CountryId) VALUES (N'ZZ PLAN IN0', @country);
SET @d = CAST(SCOPE_IDENTITY() AS int);
SET @types = (SELECT COUNT(1) FROM dbo.InstitutionType WHERE IsActive = 1);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b),
      t AS (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) - 1 AS k FROM dbo.InstitutionType WHERE IsActive = 1)
INSERT INTO dbo.Institution (InstitutionTypeId, Name, Code, SponsorKind, DioceseId, CatholicRecognitionOn, EstablishedOn, CreatedBy)
SELECT t.Id,
       CONCAT(CASE n.i % 3 WHEN 0 THEN N'Saint ' WHEN 1 THEN N'St. ' ELSE N'' END, CHAR(65 + n.i % 26), N' Plan Institution ', n.i),
       CONCAT(N'P', n.i),
       CASE WHEN n.i % 10 = 0 THEN 4 ELSE 1 END, @d,
       CASE WHEN n.i % 10 = 0 THEN '2010-01-01' END,
       DATEADD(DAY, -(n.i % 20000), CAST('2026-01-01' AS date)), 1
FROM n INNER JOIN t ON t.k = n.i % @types;

SELECT COUNT(1) AS Institutions FROM dbo.Institution WHERE DioceseId = @d;
SET @mid = (SELECT MIN(Id) FROM dbo.Institution WHERE DioceseId = @d) + 50000;

-- Warm-up (compile) of the actions checked.
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d;
EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @d, @Id = @mid;
EXEC dbo.usp_Institution_Manage @ActionId = 7, @DioceseId = @d, @Name = N'Saint Q Plan Institution 1';

SET STATISTICS IO ON;
PRINT N'=== list page 1, default order (name)'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list page 5000 (the last)'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 5000, @PageSize = 20;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list sorted by type, descending'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @SortBy = N'type', @SortDescending = 1;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list sorted by established date'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @SortBy = N'establishedOn';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list filter Independent Catholic and open'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @SponsorKind = 4, @IsActive = 1;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list search name prefix "Saint Q"'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @Search = N'Saint Q';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== list search code prefix "P5000"'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 5, @DioceseId = @d, @PageNumber = 1, @PageSize = 20, @Search = N'P5000';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== get by id'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 4, @DioceseId = @d, @Id = @mid;
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== similar names: "St Q Plan Institution 16" (finds the Saint / St. / plain variants)'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 7, @DioceseId = @d, @Name = N'St Q Plan Institution 16';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
PRINT N'=== similar names: a name with no match'; SET @t0 = SYSDATETIME();
EXEC dbo.usp_Institution_Manage @ActionId = 7, @DioceseId = @d, @Name = N'Nothing Like This At All';
PRINT CONCAT(N'ms: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()));
SET STATISTICS IO OFF;

ROLLBACK TRANSACTION;
SELECT COUNT(1) AS LeftBehind FROM dbo.Diocese WHERE Name = N'ZZ PLAN IN0';

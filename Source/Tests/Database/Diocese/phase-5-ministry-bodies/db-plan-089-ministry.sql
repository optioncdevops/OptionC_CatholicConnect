-- Plan check of script 089 (backend rule 0.28): 100,000 councils of ONE diocese with 300,000 members (three per body, three roles each), 50 people, inserted inside one transaction
-- that is rolled back at the end, then the timed calls of Diocese.usp_Ministry_Manage. A diocese holds a handful of bodies per kind in practice; this is a stress case.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-plan-089-ministry.sql      (prints one line per call: milliseconds)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

DECLARE @d int, @t0 datetime2, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Plan Ministry Diocese'); SET @d = SCOPE_IDENTITY();

CREATE TABLE #u (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);
INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, HasDiocesePortalAccess)
SELECT TOP (50) @d, CONCAT(N'plan', v.number, N'@zzplan.local'), 0x01, CONCAT(N'Plan', v.number), CONCAT(N'Person', v.number), 6, 1
FROM master.dbo.spt_values AS v WHERE v.type = N'P' AND v.number BETWEEN 1 AND 50;
INSERT INTO #u (Id, RowNo) SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) FROM dbo.UserDetails WHERE DioceseId = @d;

;WITH nums AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive)
SELECT @d, 2, CONCAT(N'Council ', RIGHT(CONCAT(N'000000', n), 6)), DATEADD(DAY, n % 9000, '1990-01-01'), CASE WHEN n % 7 = 0 THEN 0 ELSE 1 END FROM nums;

INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, Status)
SELECT g.Id, u.Id, r.Id, '2020-01-01', 1
FROM Diocese.Ministry AS g
CROSS APPLY (VALUES (1), (2), (3)) AS r (Id)
INNER JOIN #u AS u ON u.RowNo = ((g.Id + r.Id) % 50) + 1
WHERE g.DioceseId = @d;

DECLARE @ms int = (SELECT COUNT(*) FROM Diocese.MinistryMember mm INNER JOIN Diocese.Ministry g ON g.Id = mm.MinistryId WHERE g.DioceseId = @d);
PRINT CONCAT('fixture: ', @n, ' ministries, ', @ms, ' members');
UPDATE STATISTICS Diocese.Ministry; UPDATE STATISTICS Diocese.MinistryMember;

DECLARE @mid int = (SELECT TOP 1 Id FROM Diocese.Ministry WHERE DioceseId = @d AND Name = N'Council 050000'), @uid int = (SELECT TOP 1 Id FROM #u ORDER BY Id), @mem int;
CREATE TABLE #sink1 (a int, b nvarchar(100), c date, d bit, e nvarchar(max), f int);

SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @PageNumber = 1, @PageSize = 10;                                                                 PRINT CONCAT('list, default sort, first page (with compile): ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @PageNumber = 5000, @PageSize = 10;                                                               PRINT CONCAT('list, default sort, page 5000: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @SortBy = N'name', @SortDescending = 1, @PageNumber = 1, @PageSize = 10;                          PRINT CONCAT('list, name descending: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @SortBy = N'establishedOn', @SortDescending = 1, @PageNumber = 1, @PageSize = 10;                 PRINT CONCAT('list, establishedOn descending: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @SortBy = N'status', @PageNumber = 1, @PageSize = 10;                                            PRINT CONCAT('list, status: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @Search = N'Council 0500', @PageNumber = 1, @PageSize = 10;                                     PRINT CONCAT('list, prefix search (100 matches): ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 5, @DioceseId = @d, @Kind = 2, @Search = N'NoSuchBody', @PageNumber = 1, @PageSize = 10;                                      PRINT CONCAT('list, search with no match: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 4, @DioceseId = @d, @Kind = 2, @Id = @mid;                                                                                        PRINT CONCAT('get by id with its 3 members: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); EXEC Diocese.usp_Ministry_Manage @ActionId = 6, @DioceseId = @d, @Kind = 2, @Search = N'Plan1', @PageSize = 10;                                                                 PRINT CONCAT('options, search of the people: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
CREATE TABLE #x (Result int, ErrorRow int);
SET @t0 = SYSDATETIME(); INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 7, @DioceseId = @d, @Kind = 2, @Id = @mid, @UserId = @uid, @ManagementRoleId = 8, @DateFrom = '2021-01-01', @Status = 1;     PRINT CONCAT('member add: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SELECT @mem = Result FROM #x;
SET @t0 = SYSDATETIME(); INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 8, @DioceseId = @d, @Kind = 2, @MemberId = @mem, @UserId = @uid, @ManagementRoleId = 8, @DateFrom = '2021-06-01', @Status = 2; PRINT CONCAT('member update: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 9, @DioceseId = @d, @Kind = 2, @MemberId = @mem;                                                                        PRINT CONCAT('member remove: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');
SET @t0 = SYSDATETIME(); INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 3, @DioceseId = @d, @Kind = 2, @Id = @mid;                                                                              PRINT CONCAT('delete with 3 members: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms');

-- a save of one body with 200 members (the API limit), through the JSON list
DECLARE @json nvarchar(max) = (SELECT TOP (200) m.UserId, m.ManagementRoleId, m.DateFrom, m.Status FROM (SELECT u.Id AS UserId, r.Id AS ManagementRoleId, '2020-01-01' AS DateFrom, 1 AS Status
                                                                                   FROM #u AS u CROSS APPLY (VALUES (1), (2), (3), (4)) AS r (Id)) AS m FOR JSON PATH);
SET @t0 = SYSDATETIME(); INSERT #x EXEC Diocese.usp_Ministry_Manage @ActionId = 1, @DioceseId = @d, @Kind = 2, @Name = N'Council With 200 Members', @EstablishedOn = '2000-01-01', @Members = @json;
DECLARE @res int = (SELECT TOP 1 Result FROM #x ORDER BY Result DESC);
PRINT CONCAT('insert with 200 members as JSON: ', DATEDIFF(MILLISECOND, @t0, SYSDATETIME()), ' ms, result ', @res);

ROLLBACK TRANSACTION;
SELECT COUNT(*) AS LeftOverDioceses FROM dbo.Diocese WHERE Name = N'ZZ Plan Ministry Diocese';
GO

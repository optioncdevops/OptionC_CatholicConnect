-- Plan check of script 100 (phase 8): Diocese.usp_Announcement_Manage on 100,000 announcements, everything rolled back.
-- Run on the shared development database:
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -v SCRIPT100="<full path of 100_dbo_Announcement.sql>" DIOCESES=<1 or 100> -i db-plan-100-announcement.sql
-- (the connection values only from the user-secrets of the Diocese API, never in a file). The script is applied INSIDE the transaction (so a defect found here is fixed before it is
-- ever applied for real), 100,000 rows are seeded, every case is run twice (pass 1 compiles the procedure, pass 2 is the steady state that is recorded) with the time of each call
-- and STATISTICS IO, and the transaction is rolled back; the last queries prove the rows are gone.
-- DIOCESES=1: all 100,000 announcements belong to the caller's diocese (the worst case: every list reads a whole diocese). DIOCESES=100: 100 fictional dioceses of 1,000 each, the
-- caller's diocese 1 holds 1,000 (the realistic shape of a big shared table).
-- Seed: titles unique, DateFrom spread over about 1,000 days back, 10 percent with no end, the others ending 0 to 400 days after the start, the author alternating between the two
-- development users (1 Admin, 2 Pastor), one to two audience codes each (All, Parish, Diocese Ministries Head, roles), and one council where user 2 is the President (so the head
-- branch is active). Cases: Admin page 1, deep page sorted by title, search, previous range; Pastor page 1, deep page, previous range, search; get by id; options; update; insert.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO

:r $(SCRIPT100)
GO

DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Dioceses int = $(DIOCESES);

;WITH K AS (SELECT TOP (@Dioceses - 1) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS k FROM sys.all_columns)
INSERT INTO dbo.Diocese (Name) SELECT CONCAT(N'Plan Check Diocese ', k) FROM K;

DECLARE @Ids TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, DioceseId int NOT NULL);
INSERT INTO @Ids (DioceseId) SELECT Id FROM dbo.Diocese ORDER BY CASE WHEN Id = 1 THEN 0 ELSE 1 END, Id;

;WITH N AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS n FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b)
INSERT INTO dbo.Announcement (DioceseId, ParishId, Title, Content, DateFrom, DateTo, CreatedBy)
SELECT (SELECT DioceseId FROM @Ids WHERE RowNo = 1 + (n % @Dioceses)), NULL, CONCAT(N'Plan Check ', RIGHT(CONCAT(N'000000', n), 6)), N'Plan check text', DATEADD(day, -(n % 1000), @Today),
       CASE WHEN n % 10 = 0 THEN NULL ELSE DATEADD(day, (n % 400) - (n % 1000), @Today) END, 1 + (n % 2)
FROM N;

-- Some rows end before they start by the arithmetic above: make DateTo never before DateFrom.
UPDATE dbo.Announcement SET DateTo = DateFrom WHERE DateTo IS NOT NULL AND DateTo < DateFrom AND Title LIKE N'Plan Check %';

INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId)
SELECT a.Id, c.Code
FROM dbo.Announcement AS a
CROSS APPLY (VALUES (CASE a.Id % 11 WHEN 0 THEN -1 WHEN 1 THEN -3 WHEN 2 THEN -5 WHEN 3 THEN 5 WHEN 4 THEN 6 WHEN 5 THEN 7 WHEN 6 THEN 8 WHEN 7 THEN 9 WHEN 8 THEN 10 ELSE 35 END)) AS c (Code)
WHERE a.Title LIKE N'Plan Check %';

INSERT INTO dbo.AnnouncementAudience (AnnouncementId, AudienceId)
SELECT a.Id, -1 FROM dbo.Announcement AS a WHERE a.Title LIKE N'Plan Check %' AND a.Id % 11 <> 0 AND a.Id % 3 = 0;

INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, CreatedBy) VALUES (1, 2, N'Plan Check Council', '2020-01-01', 1);
INSERT INTO Diocese.MinistryMember (MinistryId, UserId, ManagementRoleId, DateFrom, CreatedBy) VALUES (SCOPE_IDENTITY(), 2, 2, '2020-01-01', 1);
GO

UPDATE STATISTICS dbo.Announcement;
UPDATE STATISTICS dbo.AnnouncementAudience;
GO

SELECT COUNT(1) AS SeededAnnouncements FROM dbo.Announcement WHERE Title LIKE N'Plan Check %';
SELECT COUNT(1) AS SeededAudienceRows FROM dbo.AnnouncementAudience;
GO

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
DECLARE @t datetime2(3);
DECLARE @pass int = 1;
WHILE @pass <= 2
BEGIN
PRINT CONCAT('##### pass ', @pass);

PRINT '=== Admin (user 1): page 1, default sort, current announcements';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 1, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Admin: deep page 2000 by title';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 1, @PageNumber = 2000, @PageSize = 20, @SortBy = N'title';
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Admin: search prefix, page 1';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 1, @PageNumber = 1, @PageSize = 20, @Search = N'Plan Check 05';
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Admin: previous announcements range (2 years back to today)';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 1, @PageNumber = 1, @PageSize = 20, @FromDate = '2024-01-01', @ToDate = '2026-12-31';
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Pastor (user 2, role 6, a council President): page 1, default';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 2, @PageNumber = 1, @PageSize = 20;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Pastor: deep page by dateTo descending';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 2, @PageNumber = 500, @PageSize = 20, @SortBy = N'dateTo', @SortDescending = 1;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Pastor: previous announcements range';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 2, @PageNumber = 1, @PageSize = 20, @FromDate = '2024-01-01', @ToDate = '2026-12-31';
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Pastor: search prefix';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 5, @DioceseId = 1, @CallerId = 2, @PageNumber = 1, @PageSize = 20, @Search = N'Plan Check 05';
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
DECLARE @SomeId int = (SELECT TOP (1) Id FROM dbo.Announcement WHERE Title = N'Plan Check 050000');
PRINT '=== Admin: get by id';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 4, @DioceseId = 1, @CallerId = 1, @Id = @SomeId;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Pastor: get by id';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 4, @DioceseId = 1, @CallerId = 2, @Id = @SomeId;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Options';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 6, @DioceseId = 1, @CallerId = 1;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
SET @pass += 1;
END

PRINT '=== Update by the author (user 2 owns even ids)';
DECLARE @Own int = (SELECT TOP (1) Id FROM dbo.Announcement WHERE Title = N'Plan Check 050100');
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 2, @DioceseId = 1, @CallerId = 1, @Id = @Own, @Title = N'Plan Check 050100 Changed', @Content = N'x', @DateFrom = '2026-01-01', @DateTo = NULL, @Audiences = N'[-1, 5]', @UpdatedBy = 1;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));
PRINT '=== Insert (a new title among 100,000)';
SET @t = SYSDATETIME();
EXEC Diocese.usp_Announcement_Manage @ActionId = 1, @DioceseId = 1, @CallerId = 1, @Title = N'Plan Check New', @Content = N'x', @DateFrom = '2026-01-01', @DateTo = NULL, @Audiences = N'[-1, 5]', @CreatedBy = 1;
PRINT CONCAT('ms: ', DATEDIFF(millisecond, @t, SYSDATETIME()));

SET STATISTICS IO OFF;
SET STATISTICS TIME OFF;
GO

ROLLBACK TRANSACTION;
GO

SELECT COUNT(1) AS AnnouncementsAfterRollback FROM dbo.Announcement WHERE Title LIKE N'Plan Check %';
SELECT COUNT(1) AS CouncilsAfterRollback FROM Diocese.Ministry WHERE Name = N'Plan Check Council';
GO

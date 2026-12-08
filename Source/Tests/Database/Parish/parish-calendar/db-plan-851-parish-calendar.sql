-- Plan check of script 851 (Parish Calendar, ActionId 5): 100,000 single items of one parish spread over 10 years plus 200 recurring items, inserted and rolled
-- back; reads and time of a 42-day month grid and of the location-conflict insert. Run like the db-test script; prints STATISTICS IO / TIME.
SET NOCOUNT ON;
BEGIN TRANSACTION;

DECLARE @P int = (SELECT TOP (1) Id FROM dbo.Parish WHERE MainParishId IS NULL AND IsDeleted = 0 ORDER BY CASE WHEN Code = N'DEVPARISH' THEN 0 ELSE 1 END, Id);

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO Parish.CalendarItem (ParishId, CategoryId, Title, Location, IsAllDay, StartsAt, EndsAt, Recurrence, Status)
SELECT @P, 2 + k % 15, CONCAT(N'Plan Item ', k), CONCAT(N'Room ', k % 50), 0,
       DATEADD(MINUTE, (k % 12) * 60, DATEADD(DAY, k % 3650, CAST('2026-01-01T08:00:00' AS datetime2(0)))),
       DATEADD(MINUTE, (k % 12) * 60 + 45, DATEADD(DAY, k % 3650, CAST('2026-01-01T08:00:00' AS datetime2(0)))), 0, 1
FROM n;

;WITH n AS (SELECT TOP (200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_objects)
INSERT INTO Parish.CalendarItem (ParishId, CategoryId, Title, IsAllDay, StartsAt, EndsAt, Recurrence, Status)
SELECT @P, 16, CONCAT(N'Plan Recurring ', k), 0, DATEADD(DAY, k, CAST('2026-01-01T16:00:00' AS datetime2(0))), DATEADD(DAY, k, CAST('2026-01-01T17:00:00' AS datetime2(0))), 1 + k % 4, 1
FROM n;

CREATE TABLE #cal (SourceKind tinyint, SourceId int, CategoryId tinyint, Title nvarchar(150), StartDate date, EndDate date, StartTime time(0), EndTime time(0),
                   Location nvarchar(150), Coordinator nvarchar(100), GroupName nvarchar(150), Notes nvarchar(200), Status tinyint);
CREATE TABLE #x (Result int);

SET STATISTICS IO, TIME ON;
INSERT INTO #cal EXEC Parish.usp_ParishCalendar_Manage @ActionId = 5, @ParishId = @P, @FromDate = '2030-02-23', @ToDate = '2030-04-05';
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 14, @Title = N'Plan Conflict', @Location = N'Room 7', @IsAllDay = 0,
     @StartsAt = '2030-03-10T08:00:00', @EndsAt = '2030-03-10T23:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SET STATISTICS IO, TIME OFF;

-- a second (warm) run of the month, timed without statistics
DECLARE @t0 datetime2(7) = SYSDATETIME();
DELETE FROM #cal;
INSERT INTO #cal EXEC Parish.usp_ParishCalendar_Manage @ActionId = 5, @ParishId = @P, @FromDate = '2030-02-23', @ToDate = '2030-04-05';
SELECT DATEDIFF(MILLISECOND, @t0, SYSDATETIME()) AS WarmCalendarMs;

SELECT COUNT(*) AS CalendarRows, SUM(CASE WHEN SourceKind = 1 THEN 1 ELSE 0 END) AS ItemRows FROM #cal;
SELECT Result AS ConflictInsertResult FROM #x;

ROLLBACK TRANSACTION;

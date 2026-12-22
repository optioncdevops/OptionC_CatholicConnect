-- Test of script 945 (Events: monthly on the same weekday). One transaction that is rolled back: 551 and then 945 are applied inside it, so the database is left as it was.
-- Run from Source/Database/2.Script (the :r paths are relative to it): sqlcmd -C -I -b -W -d optionccom_parish -i ..\..\Tests\Database\Diocese\db-test-945-event-monthly-weekday.sql
-- Every line of the result must say Pass. It needs one diocese and one event category; the seeded events are made up and none is kept.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
:r 551_dbo_ChurchEvent_SearchAllColumns.sql
GO
SET NOCOUNT ON;
CREATE TABLE #Result (Id int IDENTITY (1, 1), Name nvarchar(200), Outcome nvarchar(300));
CREATE TABLE #Ctx (DioceseId int, CategoryId int);
CREATE TABLE #Cal (Run int NULL, EventId int, Title nvarchar(200), CategoryId int, CategoryName nvarchar(200), OccurrenceStart char(10), OccurrenceEnd char(10), IsAllDay bit, TimeFrom char(5), TimeTo char(5), IsDiocese bit);
INSERT INTO #Ctx SELECT (SELECT MAX(Id) FROM dbo.Diocese WHERE IsDeleted = 0), (SELECT TOP (1) Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL ORDER BY Id);
-- One-off, weekly and monthly events from many start dates (the 28th to the 31st included), one and three days long.
INSERT INTO dbo.ChurchEvent (DioceseId, CategoryId, Title, StartDate, EndDate, IsAllDay, Recurrence, RecurrenceUntil, ShortDescription, Description, IsRegistrationRequired, Status, PublishAt, IsFeatured, AllParishes, CreatedBy)
SELECT c.DioceseId, c.CategoryId, N'qa945 old', x.D, DATEADD(DAY, l.N, x.D), 1, r.R, CASE WHEN r.R > 0 THEN DATEADD(MONTH, 11, x.D) END, N'x', N'x', 0, 2, '2026-01-01', 0, 1, 0
FROM #Ctx AS c CROSS JOIN (VALUES (0), (1), (2)) AS r (R) CROSS JOIN (VALUES (0), (2)) AS l (N)
CROSS JOIN (SELECT DATEADD(DAY, n.N, CONVERT(date, '20280101')) AS D FROM (VALUES (0), (3), (9), (27), (28), (29), (30), (45), (59), (89), (120)) AS n (N)) AS x;
GO
DECLARE @D int = (SELECT DioceseId FROM #Ctx), @From date = '20280101', @To date;
WHILE @From < '20290601'
BEGIN
    SET @To = DATEADD(DAY, 41, @From);
    INSERT INTO #Cal (EventId, Title, CategoryId, CategoryName, OccurrenceStart, OccurrenceEnd, IsAllDay, TimeFrom, TimeTo, IsDiocese)
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = 0, @CanManage = 1, @FromDate = @From, @ToDate = @To;
    SET @From = DATEADD(DAY, 42, @From);
END
UPDATE #Cal SET Run = 551;
GO
:r 945_dbo_ChurchEvent_MonthlyWeekday.sql
GO
SET NOCOUNT ON;
DECLARE @D int = (SELECT DioceseId FROM #Ctx), @C int = (SELECT CategoryId FROM #Ctx), @From date = '20280101', @To date;
WHILE @From < '20290601'
BEGIN
    SET @To = DATEADD(DAY, 41, @From);
    INSERT INTO #Cal (EventId, Title, CategoryId, CategoryName, OccurrenceStart, OccurrenceEnd, IsAllDay, TimeFrom, TimeTo, IsDiocese)
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = 0, @CanManage = 1, @FromDate = @From, @ToDate = @To;
    SET @From = DATEADD(DAY, 42, @From);
END
UPDATE #Cal SET Run = 945 WHERE Run IS NULL;
INSERT INTO #Result SELECT N'None, weekly and monthly give the same calendar as before (' + CAST((SELECT COUNT(*) FROM #Cal WHERE Run = 551) AS nvarchar(10)) + N' occurrences)',
    CASE WHEN (SELECT COUNT(*) FROM #Cal WHERE Run = 551) > 200 AND (SELECT COUNT(*) FROM #Cal WHERE Run = 551) = (SELECT COUNT(*) FROM #Cal WHERE Run = 945)
          AND NOT EXISTS (SELECT EventId, OccurrenceStart, OccurrenceEnd FROM #Cal WHERE Run = 551 EXCEPT SELECT EventId, OccurrenceStart, OccurrenceEnd FROM #Cal WHERE Run = 945) THEN N'Pass' ELSE N'FAIL' END;

-- The function against a plain calendar: every start date of 2026 to 2029 and the 13 months from it. The expected day is found by ranking the days of the month.
WITH N AS (SELECT TOP (1900) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS N FROM sys.all_columns),
Days AS (SELECT DATEADD(DAY, N, CONVERT(date, '20260101')) AS D FROM N)
SELECT D, DATEDIFF(MONTH, '20260101', D) AS M, DATEDIFF(DAY, '19000101', D) % 7 AS W, ROW_NUMBER() OVER (PARTITION BY DATEDIFF(MONTH, '20260101', D), DATEDIFF(DAY, '19000101', D) % 7 ORDER BY D) AS Nth,
       ROW_NUMBER() OVER (PARTITION BY DATEDIFF(MONTH, '20260101', D), DATEDIFF(DAY, '19000101', D) % 7 ORDER BY D DESC) AS FromEnd
INTO #Days FROM Days;
DECLARE @Wrong int, @Checked int;
SELECT @Checked = COUNT(*), @Wrong = SUM(CASE WHEN w.OccurrenceDate = e.D THEN 0 ELSE 1 END)
FROM #Days AS s CROSS JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11), (12)) AS k (K)
INNER JOIN #Days AS e ON e.M = s.M + k.K AND e.W = s.W AND ((s.Nth < 5 AND e.Nth = s.Nth) OR (s.Nth = 5 AND e.FromEnd = 1))
CROSS APPLY dbo.fn_ChurchEvent_WeekdayOfMonth(s.D, k.K) AS w
WHERE s.D < '20300101';
INSERT INTO #Result SELECT N'The weekday of the month equals a plain calendar (' + CAST(@Checked AS nvarchar(10)) + N' dates)', CASE WHEN @Wrong = 0 AND @Checked = 1461 * 13 THEN N'Pass' ELSE N'FAIL ' + CAST(@Wrong AS nvarchar(10)) END;

-- Every first Friday from 4 December 2026, and every last Saturday from 30 January 2027 (a fifth Saturday).
INSERT INTO dbo.ChurchEvent (DioceseId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, Recurrence, RecurrenceUntil, ShortDescription, Description, IsRegistrationRequired, Status, PublishAt, IsFeatured, AllParishes, CreatedBy)
VALUES (@D, @C, N'qa945 friday', '20261204', '20261204', 0, '18:00', '19:00', 3, '20271204', N'x', N'x', 0, 2, '2026-01-01', 0, 1, 0), (@D, @C, N'qa945 saturday', '20270130', '20270130', 1, NULL, NULL, 3, '20270630', N'x', N'x', 0, 2, '2026-01-01', 0, 1, 0);
SET @From = '20261101';
WHILE @From < '20280201'
BEGIN
    SET @To = DATEADD(DAY, 41, @From);
    INSERT INTO #Cal (EventId, Title, CategoryId, CategoryName, OccurrenceStart, OccurrenceEnd, IsAllDay, TimeFrom, TimeTo, IsDiocese)
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = 0, @CanManage = 1, @FromDate = @From, @ToDate = @To;
    SET @From = DATEADD(DAY, 42, @From);
END
DECLARE @Friday nvarchar(300) = (SELECT STRING_AGG(OccurrenceStart, ' ') WITHIN GROUP (ORDER BY OccurrenceStart) FROM #Cal WHERE Run IS NULL AND Title = N'qa945 friday');
DECLARE @Saturday nvarchar(300) = (SELECT STRING_AGG(OccurrenceStart, ' ') WITHIN GROUP (ORDER BY OccurrenceStart) FROM #Cal WHERE Run IS NULL AND Title = N'qa945 saturday');
INSERT INTO #Result SELECT N'Every first Friday, up to Repeat Until', CASE WHEN @Friday = N'2026-12-04 2027-01-01 2027-02-05 2027-03-05 2027-04-02 2027-05-07 2027-06-04 2027-07-02 2027-08-06 2027-09-03 2027-10-01 2027-11-05 2027-12-03' THEN N'Pass' ELSE N'FAIL ' + ISNULL(@Friday, N'none') END;
INSERT INTO #Result SELECT N'A fifth Saturday repeats on the last Saturday', CASE WHEN @Saturday = N'2027-01-30 2027-02-27 2027-03-27 2027-04-24 2027-05-29 2027-06-26' THEN N'Pass' ELSE N'FAIL ' + ISNULL(@Saturday, N'none') END;
INSERT INTO #Result SELECT N'Names: ' + STRING_AGG(n.RecurrenceName, N' / ') WITHIN GROUP (ORDER BY r.R), CASE WHEN STRING_AGG(n.RecurrenceName, N'/') WITHIN GROUP (ORDER BY r.R) = N'None/Weekly/Monthly On Day 4/Monthly On The First Friday' THEN N'Pass' ELSE N'FAIL' END
FROM (VALUES (0), (1), (2), (3)) AS r (R) CROSS APPLY dbo.fn_ChurchEvent_Recurrence(r.R, '20261204') AS n;
SELECT Name, Outcome FROM #Result ORDER BY Id;
PRINT 'List search "first friday": expected the event qa945 friday only (plus real events with that rule), count 1';
EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @CallerId = 0, @CanManage = 1, @Search = N'first friday', @PageNumber = 1, @PageSize = 10;
GO
ROLLBACK TRANSACTION;
GO

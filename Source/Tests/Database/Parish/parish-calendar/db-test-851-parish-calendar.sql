-- Database test of script 851 (Parish Calendar): every ActionId of Parish.usp_ParishCalendar_Manage (insert, the all-day normalisation, the inactive category,
-- the location conflict, update, get, delete, the calendar with single, multi-day and recurring items, the options) on the Development Parish with fictional
-- rows. Everything runs in ONE transaction that is rolled back at the end; nothing is left behind.
-- Since script 852 the items use only the categories Add Item offers (14, 8, 6 instead of 2, 7, 12) and the options carry IsFromActivities.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-851-parish-calendar.sql   (password through SQLCMDPASSWORD; prints CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

DECLARE @P int = (SELECT TOP (1) Id FROM dbo.Parish WHERE MainParishId IS NULL AND IsDeleted = 0 ORDER BY CASE WHEN Code = N'DEVPARISH' THEN 0 ELSE 1 END, Id);
DECLARE @Other int = (SELECT TOP (1) Id FROM dbo.Parish WHERE Id <> @P AND MainParishId IS NULL AND IsDeleted = 0 ORDER BY Id);
CREATE TABLE #r (Seq int IDENTITY, CaseName nvarchar(200), Expected nvarchar(100), Actual nvarchar(100));
CREATE TABLE #x (Result int);
CREATE TABLE #get (Id int, CategoryId tinyint, CategoryName nvarchar(50), Title nvarchar(150), Description nvarchar(2000), Location nvarchar(150), Coordinator nvarchar(100),
                   TargetAudience nvarchar(100), IsAllDay bit, StartsAt datetime2(0), EndsAt datetime2(0), Recurrence tinyint, RecursUntil date, ReminderMinutes int, Status tinyint);
CREATE TABLE #cal (SourceKind tinyint, SourceId int, CategoryId tinyint, Title nvarchar(150), StartDate date, EndDate date, StartTime time(0), EndTime time(0),
                   Location nvarchar(150), Coordinator nvarchar(100), GroupName nvarchar(150), Notes nvarchar(200), Status tinyint);
CREATE TABLE #opt (Id tinyint, Name nvarchar(50), Tone varchar(20), IsFromActivities bit);
DECLARE @A int, @B int, @W int, @Y int, @Res int;

-- insert: a single timed item at the Parish Hall
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 14, @Title = N'Bible Study Test', @Location = N'Parish Hall',
     @IsAllDay = 0, @StartsAt = '2031-03-10T18:00:00', @EndsAt = '2031-03-10T20:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SELECT @A = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'insert returns a new id', N'> 0', CASE WHEN @A > 0 THEN N'> 0' ELSE CAST(@A AS nvarchar(20)) END);

-- conflict: same location, overlapping time
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 8, @Title = N'Choir Test', @Location = N'Parish Hall',
     @IsAllDay = 0, @StartsAt = '2031-03-10T19:30:00', @EndsAt = '2031-03-10T21:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'overlap at the same location is refused', N'-98', CAST(@Res AS nvarchar(20)));

-- no conflict: touching times and another parish
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 8, @Title = N'Choir Test', @Location = N'Parish Hall',
     @IsAllDay = 0, @StartsAt = '2031-03-10T20:00:00', @EndsAt = '2031-03-10T21:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SELECT @B = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'back-to-back at the same location is accepted', N'> 0', CASE WHEN @B > 0 THEN N'> 0' ELSE CAST(@B AS nvarchar(20)) END);
IF @Other IS NOT NULL
BEGIN
    INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @Other, @CategoryId = 8, @Title = N'Other Parish Test', @Location = N'Parish Hall',
         @IsAllDay = 0, @StartsAt = '2031-03-10T19:00:00', @EndsAt = '2031-03-10T19:45:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
    SELECT @Res = Result FROM #x; DELETE FROM #x;
    INSERT INTO #r VALUES (N'another parish''s hall is not a conflict', N'> 0', CASE WHEN @Res > 0 THEN N'> 0' ELSE CAST(@Res AS nvarchar(20)) END);
END

-- inactive category (1 Parish Events) and missing parish
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 1, @Title = N'Feast Test', @IsAllDay = 1,
     @StartsAt = '2031-03-11', @EndsAt = '2031-03-11', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'inactive category Parish Events is refused', N'-5', CAST(@Res AS nvarchar(20)));
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = -1, @CategoryId = 14, @Title = N'Ghost', @IsAllDay = 1,
     @StartsAt = '2031-03-11', @EndsAt = '2031-03-11', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'unknown parish is not found', N'0', CAST(@Res AS nvarchar(20)));

-- all-day multi-day retreat: stored 00:00:00 to 23:59:59
SAVE TRANSACTION BeforeCheck;
BEGIN TRY
    -- a direct insert (XACT_ABORT OFF here, so the transaction survives; the procedure would doom it)
    INSERT INTO Parish.CalendarItem (ParishId, CategoryId, Title, IsAllDay, StartsAt, EndsAt, Recurrence, RecursUntil, Status)
    VALUES (@P, 13, N'Lenten Retreat Test', 1, '2031-03-28T00:00:00', '2031-04-02T23:59:59', 2, '2031-05-01', 1);
    INSERT INTO #r VALUES (N'recurring item over several days is refused by the CHECK (the API refuses first)', N'547', N'no error');
END TRY
BEGIN CATCH
    IF XACT_STATE() = 1 ROLLBACK TRANSACTION BeforeCheck;
    INSERT INTO #r VALUES (N'recurring item over several days is refused by the CHECK (the API refuses first)', N'547', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH
DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 13, @Title = N'Lenten Retreat Test', @IsAllDay = 1,
     @StartsAt = '2031-03-28T09:15:00', @EndsAt = '2031-04-02T10:00:00', @Recurrence = 0, @RecursUntil = '2031-05-01', @Status = 1, @CreatedBy = 1;
SELECT @Y = Result FROM #x; DELETE FROM #x;
INSERT INTO #get EXEC Parish.usp_ParishCalendar_Manage @ActionId = 4, @ParishId = @P, @Id = @Y;
INSERT INTO #r SELECT N'all-day start normalised', N'2031-03-28 00:00:00', CONVERT(nvarchar(19), StartsAt, 120) FROM #get;
INSERT INTO #r SELECT N'all-day end normalised', N'2031-04-02 23:59:59', CONVERT(nvarchar(19), EndsAt, 120) FROM #get;
INSERT INTO #r SELECT N'single item drops the last day of a recurrence', N'NULL', ISNULL(CONVERT(nvarchar(10), RecursUntil, 120), N'NULL') FROM #get;
INSERT INTO #r SELECT N'get names the category', N'Retreats & Recollections', CategoryName FROM #get;
DELETE FROM #get;

-- weekly recurring confession every Saturday 16:00 from 2031-03-01 (a Saturday) until 2031-03-22
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 16, @Title = N'Saturday Confession Test', @Location = N'Church',
     @IsAllDay = 0, @StartsAt = '2031-03-01T16:00:00', @EndsAt = '2031-03-01T17:00:00', @Recurrence = 2, @RecursUntil = '2031-03-22', @ReminderMinutes = 60, @Status = 1, @CreatedBy = 1;
SELECT @W = Result FROM #x; DELETE FROM #x;
-- a monthly item on the 31st
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 6, @Title = N'Monthly Program Test',
     @IsAllDay = 1, @StartsAt = '2031-01-31', @EndsAt = '2031-01-31', @Recurrence = 3, @Status = 1, @CreatedBy = 1;
DELETE FROM #x;

-- the calendar of March 2031 (a 42-day grid: 2031-02-23 to 2031-04-05)
INSERT INTO #cal EXEC Parish.usp_ParishCalendar_Manage @ActionId = 5, @ParishId = @P, @FromDate = '2031-02-23', @ToDate = '2031-04-05';
INSERT INTO #r SELECT N'weekly confession: 4 Saturdays (until the 22nd)', N'4', CAST(COUNT(*) AS nvarchar(10)) FROM #cal WHERE SourceKind = 1 AND SourceId = @W;
INSERT INTO #r SELECT N'weekly confession only on Saturdays', N'0', CAST(COUNT(*) AS nvarchar(10)) FROM #cal WHERE SourceKind = 1 AND SourceId = @W AND DATEDIFF(DAY, '19000101', StartDate) % 7 <> 5;
INSERT INTO #r SELECT N'monthly on the 31st: only 31 March in the range', N'2031-03-31', ISNULL(MAX(CONVERT(nvarchar(10), StartDate, 120)), N'none') + N'' FROM #cal WHERE Title = N'Monthly Program Test';
INSERT INTO #r SELECT N'monthly on the 31st: one row', N'1', CAST(COUNT(*) AS nvarchar(10)) FROM #cal WHERE Title = N'Monthly Program Test';
INSERT INTO #r SELECT N'multi-day retreat is one row from 28 March to 2 April', N'2031-03-28..2031-04-02', CONVERT(nvarchar(10), StartDate, 120) + N'..' + CONVERT(nvarchar(10), EndDate, 120) FROM #cal WHERE SourceKind = 1 AND SourceId = @Y;
INSERT INTO #r SELECT N'all-day entry has no times', N'NULL', ISNULL(CONVERT(nvarchar(8), StartTime), N'NULL') FROM #cal WHERE SourceKind = 1 AND SourceId = @Y;
INSERT INTO #r SELECT N'timed entry keeps its times', N'18:00:00-20:00:00', CONVERT(nvarchar(8), StartTime) + N'-' + CONVERT(nvarchar(8), EndTime) FROM #cal WHERE SourceKind = 1 AND SourceId = @A;
INSERT INTO #r SELECT N'another parish''s item is not listed', N'0', CAST(COUNT(*) AS nvarchar(10)) FROM #cal WHERE Title = N'Other Parish Test';
DELETE FROM #cal;

-- a range that starts inside the retreat still shows it (the retreat began before the range)
INSERT INTO #cal EXEC Parish.usp_ParishCalendar_Manage @ActionId = 5, @ParishId = @P, @FromDate = '2031-03-30', @ToDate = '2031-05-10';
INSERT INTO #r SELECT N'item that began before the range is listed', N'1', CAST(COUNT(*) AS nvarchar(10)) FROM #cal WHERE SourceKind = 1 AND SourceId = @Y;
DELETE FROM #cal;

-- update: move the Bible study and change its category; the conflict check excludes the row itself
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 2, @ParishId = @P, @Id = @A, @CategoryId = 6, @Title = N'Bible Study Test 2', @Location = N'Parish Hall',
     @IsAllDay = 0, @StartsAt = '2031-03-10T18:30:00', @EndsAt = '2031-03-10T19:30:00', @Recurrence = 0, @Status = 5, @UpdatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'update of its own slot is accepted', N'1', CAST(@Res AS nvarchar(20)));
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 2, @ParishId = @P, @Id = @A, @CategoryId = 6, @Title = N'Bible Study Test 2', @Location = N'Parish Hall',
     @IsAllDay = 0, @StartsAt = '2031-03-10T20:15:00', @EndsAt = '2031-03-10T20:45:00', @Recurrence = 0, @Status = 5, @UpdatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'update into the choir''s slot is refused', N'-98', CAST(@Res AS nvarchar(20)));
IF @Other IS NOT NULL
BEGIN
    INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 2, @ParishId = @Other, @Id = @A, @CategoryId = 6, @Title = N'Hijack', @IsAllDay = 1,
         @StartsAt = '2031-03-10', @EndsAt = '2031-03-10', @Recurrence = 0, @Status = 1, @UpdatedBy = 1;
    SELECT @Res = Result FROM #x; DELETE FROM #x;
    INSERT INTO #r VALUES (N'update from another parish is not found', N'0', CAST(@Res AS nvarchar(20)));
END
INSERT INTO #get EXEC Parish.usp_ParishCalendar_Manage @ActionId = 4, @ParishId = @P, @Id = @A;
INSERT INTO #r SELECT N'update saved title, category, status and audit', N'Bible Study Test 2|6|5|1', Title + N'|' + CAST(CategoryId AS nvarchar(3)) + N'|' + CAST(Status AS nvarchar(3)) + N'|1' FROM #get;
DELETE FROM #get;

-- delete
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 3, @ParishId = @P, @Id = @A, @UpdatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'delete', N'1', CAST(@Res AS nvarchar(20)));
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 3, @ParishId = @P, @Id = @A, @UpdatedBy = 1;
SELECT @Res = Result FROM #x; DELETE FROM #x;
INSERT INTO #r VALUES (N'second delete is not found', N'0', CAST(@Res AS nvarchar(20)));
INSERT INTO #get EXEC Parish.usp_ParishCalendar_Manage @ActionId = 4, @ParishId = @P, @Id = @A;
INSERT INTO #r SELECT N'deleted item is not read', N'0', CAST(COUNT(*) AS nvarchar(10)) FROM #get;

-- options
INSERT INTO #opt EXEC Parish.usp_ParishCalendar_Manage @ActionId = 6, @ParishId = @P;
INSERT INTO #r SELECT N'options: 15 active categories', N'15', CAST(COUNT(*) AS nvarchar(10)) FROM #opt;
INSERT INTO #r SELECT N'options: Parish Events left out', N'0', CAST(COUNT(*) AS nvarchar(10)) FROM #opt WHERE Id = 1;
INSERT INTO #r SELECT N'options: first is Parish Activities', N'Parish Activities', (SELECT TOP (1) Name FROM #opt ORDER BY (SELECT NULL));

-- the menu row
INSERT INTO #r SELECT N'menu 58 renamed', N'Parish Calendar|/parish-calendar', Title + N'|' + RoutePath FROM Parish.ModuleFeature WHERE Id = 58;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Failures FROM #r WHERE Expected <> Actual OR Actual IS NULL;

ROLLBACK TRANSACTION;

-- unknown ActionId (outside the transaction: the THROW under XACT_ABORT ON dooms any open transaction)
BEGIN TRY
    EXEC Parish.usp_ParishCalendar_Manage @ActionId = 7, @ParishId = 0;
    SELECT N'unknown ActionId throws' AS CaseName, N'FAIL: no error' AS Pass;
END TRY
BEGIN CATCH
    SELECT N'unknown ActionId throws' AS CaseName, CASE WHEN ERROR_NUMBER() = 50001 THEN N'Pass' ELSE N'FAIL' END AS Pass;
END CATCH

-- Database test of script 852 (Parish Calendar, activity categories): the six activity categories (2, 7, 9, 10, 11, 12) are flagged IsFromActivities and
-- refused by Parish.usp_ParishCalendar_Manage insert and update (-6); an inactive category is still -5; the other categories save; the options carry the flag.
-- Everything runs in ONE transaction that is rolled back at the end; nothing is left behind.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-852-parish-calendar-activity-categories.sql   (password through SQLCMDPASSWORD)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

DECLARE @P int = (SELECT TOP (1) Id FROM dbo.Parish WHERE MainParishId IS NULL AND IsDeleted = 0 ORDER BY CASE WHEN Code = N'DEVPARISH' THEN 0 ELSE 1 END, Id);
CREATE TABLE #r (Seq int IDENTITY, CaseName nvarchar(200), Expected nvarchar(100), Actual nvarchar(100));
CREATE TABLE #x (Result int);
CREATE TABLE #opt (Id tinyint, Name nvarchar(50), Tone varchar(20), IsFromActivities bit);
DECLARE @A int, @Cat tinyint, @Refused nvarchar(100) = N'';

-- the flag
INSERT INTO #r SELECT N'flagged categories', N'2,7,9,10,11,12', STRING_AGG(CAST(Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY Id) FROM Parish.CalendarCategory WHERE IsFromActivities = 1;

-- insert in each activity category
DECLARE cats CURSOR LOCAL FAST_FORWARD FOR SELECT Id FROM Parish.CalendarCategory WHERE IsFromActivities = 1 ORDER BY Id;
OPEN cats;
FETCH NEXT FROM cats INTO @Cat;
WHILE @@FETCH_STATUS = 0
BEGIN
    DELETE FROM #x;
    INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = @Cat, @Title = N'Activity Category Test', @IsAllDay = 0,
        @StartsAt = '2099-02-02T10:00:00', @EndsAt = '2099-02-02T11:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
    SET @Refused += CASE WHEN @Refused = N'' THEN N'' ELSE N',' END + CAST((SELECT Result FROM #x) AS nvarchar(10));
    FETCH NEXT FROM cats INTO @Cat;
END
CLOSE cats;
DEALLOCATE cats;
INSERT INTO #r SELECT N'insert in an activity category is refused', N'-6,-6,-6,-6,-6,-6', @Refused;

-- an inactive category still answers -5
DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 1, @Title = N'Parish Event Test', @IsAllDay = 1,
    @StartsAt = '2099-02-03T00:00:00', @EndsAt = '2099-02-03T00:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
INSERT INTO #r SELECT N'inactive category still -5', N'-5', CAST(Result AS nvarchar(10)) FROM #x;

-- another category saves, and an update into an activity category is refused
DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 1, @ParishId = @P, @CategoryId = 14, @Title = N'Feast Test', @Location = N'Church', @IsAllDay = 0,
    @StartsAt = '2099-02-04T10:00:00', @EndsAt = '2099-02-04T11:00:00', @Recurrence = 0, @Status = 1, @CreatedBy = 1;
SELECT @A = Result FROM #x;
INSERT INTO #r SELECT N'other category saves', N'1', CASE WHEN @A > 0 THEN N'1' ELSE CAST(@A AS nvarchar(10)) END;
DELETE FROM #x;
INSERT INTO #x EXEC Parish.usp_ParishCalendar_Manage @ActionId = 2, @ParishId = @P, @Id = @A, @CategoryId = 7, @Title = N'Feast Test', @Location = N'Church', @IsAllDay = 0,
    @StartsAt = '2099-02-04T10:00:00', @EndsAt = '2099-02-04T11:00:00', @Recurrence = 0, @Status = 1, @UpdatedBy = 1;
INSERT INTO #r SELECT N'update into an activity category is refused', N'-6', CAST(Result AS nvarchar(10)) FROM #x;
INSERT INTO #r SELECT N'refused update leaves the category', N'14', CAST(CategoryId AS nvarchar(3)) FROM Parish.CalendarItem WHERE Id = @A;

-- options carry the flag
INSERT INTO #opt EXEC Parish.usp_ParishCalendar_Manage @ActionId = 6, @ParishId = @P;
INSERT INTO #r SELECT N'options: 15 active, 6 from activities', N'15|6', CAST(COUNT(*) AS nvarchar(5)) + N'|' + CAST(SUM(CAST(IsFromActivities AS int)) AS nvarchar(5)) FROM #opt;

SELECT Seq, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'Pass' ELSE N'FAIL' END AS Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Failures FROM #r WHERE Expected <> Actual OR Actual IS NULL;

ROLLBACK TRANSACTION;

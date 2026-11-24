-- Database check of scripts 161 (dbo.usp_ChurchEvent_Manage, the Events tables, menu and rights) and 162 (Diocese.usp_SupportData_Manage node 7), Diocese phase 11 / Parish
-- phase 15 step B (Events).
-- Everything runs inside ONE transaction that is rolled back at the end: a fictional diocese (Code starting 'CHK161') with two parishes, accounts of roles 1 and 7, then
--   part 1: every ActionId of dbo.usp_ChurchEvent_Manage with its success and refusal codes; the values a choice switches off stored NULL; the flyer replaced in place; the
--           related events of action 4; the When filter of action 5; and the CALENDAR (action 11): a weekly event gives one row per week in the month, a monthly event on the
--           31st skips the months without a 31st, a three-day weekly event overlapping the range edge is kept with its length, a draft or a not-yet-published event is not
--           shown, the targeting (parish A role 7 yes, parish B role 7 no, parish A role 1 no), the category filter, and a range over 62 days THROWs 50003;
--   part 2: Diocese.usp_SupportData_Manage node 7 (insert, duplicate, rename, system row refused, in use, delete) and node 6 unchanged;
--   part 3: the plan check: 100,000 events (40,000 diocese events: 20,000 for all parishes, 20,000 targeted to one of 100 parishes; 60,000 parish events: 30,000 in parish A,
--           30,000 over the 99 other parishes; a third with audience role 7; a tenth weekly and a fifteenth monthly; start days over ten years around today; a third
--           published) and the elapsed time and logical reads of the list, calendar and get-by-id calls.
-- Run: sqlcmd -C -I -b -i check_161.sql (the password through SQLCMDPASSWORD). The last result sets are the case table (every row must say PASS) and the timing table.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @Case TABLE (No int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200));
DECLARE @R TABLE (Result int, StoredName nvarchar(100) NULL, PreviousStoredName nvarchar(100) NULL);
DECLARE @F TABLE (StoredName nvarchar(100), OriginalName nvarchar(255) NULL, ContentType nvarchar(100));
DECLARE @Cal TABLE (EventId int, Title nvarchar(200), CategoryId int, CategoryName nvarchar(100), OccurrenceStart nvarchar(10), OccurrenceEnd nvarchar(10), IsAllDay bit, TimeFrom nvarchar(5) NULL, TimeTo nvarchar(5) NULL, IsDiocese bit);
DECLARE @NoIds dbo.NewsIdListType, @ParishA dbo.NewsIdListType, @Role7 dbo.NewsIdListType, @BadParish dbo.NewsIdListType, @BadRole dbo.NewsIdListType;
DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
DECLARE @Past datetime2(0) = DATEADD(DAY, -1, @Now), @Future datetime2(0) = DATEADD(DAY, 5, @Now);
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat1 int = (SELECT Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL AND Name = N'Diocesan');
DECLARE @Cat2 int = (SELECT Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL AND Name = N'Youth');

INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK161', N'CHK161 Diocese');
DECLARE @D int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Diocese (Code, Name) VALUES (N'CHK161X', N'CHK161 Other Diocese');
DECLARE @OtherD int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK161A', N'CHK161 Parish A', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PA int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@D, N'CHK161B', N'CHK161 Parish B', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PB int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
VALUES (@OtherD, N'CHK161O', N'CHK161 Other Parish', N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1');
DECLARE @PO int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, NULL, N'chk161.dadmin@check.local', 0x00, N'D', 1);
DECLARE @UDiocese int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PA, N'chk161.astaff@check.local', 0x00, N'A7', 7);
DECLARE @UAStaff int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PA, N'chk161.aadmin@check.local', 0x00, N'A1', 1);
DECLARE @UAAdmin int = CAST(SCOPE_IDENTITY() AS int);
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, PrimaryRoleId) VALUES (@D, @PB, N'chk161.bstaff@check.local', 0x00, N'B7', 7);
DECLARE @UBStaff int = CAST(SCOPE_IDENTITY() AS int);

INSERT INTO @ParishA (Id) VALUES (@PA);
INSERT INTO @Role7 (Id) VALUES (7);
INSERT INTO @BadParish (Id) VALUES (@PO);
INSERT INTO @BadRole (Id) VALUES (2147480000);

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 1: dbo.usp_ChurchEvent_Manage
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Weekly int, @Monthly int, @Long int, @Draft int, @Parish1 int, @Past1 int, @Rel1 int, @FileId int, @Flyer1 int, @Flyer2 int;

-- 1 insert: a weekly diocese event for parish A and role 7, Wednesdays 2 December 2026 to 27 January 2027, 18:00 to 20:00, published yesterday.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N' Weekly Adoration ',
    @StartDate = '2026-12-02', @EndDate = '2026-12-02', @IsAllDay = 0, @TimeFrom = '18:00', @TimeTo = '20:00', @Recurrence = 1, @RecurrenceUntil = '2027-01-27', @ShortDescription = N'S',
    @Description = N'<p>D</p>', @IsRegistrationRequired = 1, @RegistrationUrl = N'https://register.example', @RegistrationDeadline = '2026-12-01', @Status = 2, @PublishAt = @Past,
    @AllParishes = 0, @ParishIds = @ParishA, @RoleIds = @Role7;
SELECT @Weekly = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert weekly diocese event', N'> 0, trimmed title, 1 parish, 1 role, LastDate 2027-01-27',
    CONCAT(CASE WHEN @Weekly > 0 THEN N'> 0' ELSE CAST(@Weekly AS nvarchar(20)) END, N', ', (SELECT CASE WHEN Title = N'Weekly Adoration' THEN N'trimmed title' ELSE Title END FROM dbo.ChurchEvent WHERE Id = @Weekly),
           N', ', (SELECT COUNT(*) FROM dbo.ChurchEventParish WHERE ChurchEventId = @Weekly), N' parish, ', (SELECT COUNT(*) FROM dbo.ChurchEventRole WHERE ChurchEventId = @Weekly), N' role, LastDate ',
           (SELECT CONVERT(char(10), LastDate, 23) FROM dbo.ChurchEvent WHERE Id = @Weekly)));

-- A monthly event on the 31st (October 2026 to October 2027), all day, for all parishes; the times, the repeat end and the registration values sent are cleared when switched off.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat2, @Title = N'Month End Mass',
    @StartDate = '2026-10-31', @EndDate = '2026-10-31', @IsAllDay = 1, @TimeFrom = '09:00', @TimeTo = '10:00', @Recurrence = 2, @RecurrenceUntil = '2027-10-31', @ShortDescription = N'S',
    @Description = N'', @IsRegistrationRequired = 0, @RegistrationUrl = N'https://x.example', @RegistrationDeadline = '2026-10-01', @CostInfo = N'Free', @Status = 2, @PublishAt = @Past, @AllParishes = 1;
SELECT @Monthly = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert all-day monthly event: switched-off values stored NULL', N'> 0, times NULL, registration NULL, cost kept',
    CONCAT(CASE WHEN @Monthly > 0 THEN N'> 0' ELSE CAST(@Monthly AS nvarchar(20)) END,
           (SELECT CONCAT(CASE WHEN TimeFrom IS NULL AND TimeTo IS NULL THEN N', times NULL' ELSE N', times kept' END,
                          CASE WHEN RegistrationUrl IS NULL AND RegistrationDeadline IS NULL THEN N', registration NULL' ELSE N', registration kept' END,
                          CASE WHEN CostInfo = N'Free' THEN N', cost kept' ELSE N', cost lost' END) FROM dbo.ChurchEvent WHERE Id = @Monthly)));

-- A three-day weekly event (Friday 27 November to Sunday 29 November 2026, until 1 January 2027), all parishes.
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'Weekend Retreat',
    @StartDate = '2026-11-27', @EndDate = '2026-11-29', @IsAllDay = 1, @Recurrence = 1, @RecurrenceUntil = '2027-01-01', @ShortDescription = N'S', @Description = N'', @Status = 2,
    @PublishAt = @Past, @AllParishes = 1;
SELECT @Long = Result FROM @R;

-- A draft and a not-yet-published event inside the same month (never in the calendar of a reader; the draft never in any calendar).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'Draft Event',
    @StartDate = '2026-12-10', @EndDate = '2026-12-10', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Past, @AllParishes = 1;
SELECT @Draft = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'Future Publish',
    @StartDate = '2026-12-11', @EndDate = '2026-12-11', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = @Future, @AllParishes = 1;

DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = 999999, @Title = N'X', @StartDate = '2026-12-01',
    @EndDate = '2026-12-01', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'X', @StartDate = '2026-12-01',
    @EndDate = '2026-12-01', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1, @RoleIds = @BadRole;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'X', @StartDate = '2026-12-01',
    @EndDate = '2026-12-01', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 0, @ParishIds = @BadParish;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'X', @StartDate = '2026-12-01',
    @EndDate = '2026-12-01', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 0;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @CategoryId = @Cat1, @Title = N'X', @StartDate = '2026-12-01',
    @EndDate = '2026-12-01', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1;
INSERT INTO @Case VALUES (N'1 insert refused: category, role, parish of another diocese, no parish, no Read/Write', N'-5, -6, -7, -7, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- A parish event of parish A (AllParishes and parishes sent are ignored).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @CategoryId = @Cat2, @Title = N'Parish Draft',
    @StartDate = '2026-12-15', @EndDate = '2026-12-15', @ShortDescription = N'S', @Description = N'', @Status = 1, @PublishAt = @Now, @AllParishes = 1, @ParishIds = @BadParish;
SELECT @Parish1 = Result FROM @R;
INSERT INTO @Case VALUES (N'1 insert parish event (AllParishes and parishes ignored)', N'> 0, AllParishes 0, 0 parishes',
    CONCAT(CASE WHEN @Parish1 > 0 THEN N'> 0' ELSE CAST(@Parish1 AS nvarchar(20)) END, N', AllParishes ', (SELECT CAST(AllParishes AS int) FROM dbo.ChurchEvent WHERE Id = @Parish1), N', ',
           (SELECT COUNT(*) FROM dbo.ChurchEventParish WHERE ChurchEventId = @Parish1), N' parishes'));

-- 2 update
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Weekly, @CategoryId = @Cat1, @Title = N'Hijack',
    @StartDate = '2026-12-02', @EndDate = '2026-12-02', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = @Past;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 2, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Parish1, @CategoryId = @Cat2, @Title = N'Parish Live',
    @StartDate = '2026-12-15', @EndDate = '2026-12-15', @ShortDescription = N'S', @Description = N'<p>x</p>', @Status = 2, @PublishAt = @Past, @ExpiresAt = @Future, @IsFeatured = 1;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 2, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @Id = @Weekly, @CategoryId = @Cat1, @Title = N'X',
    @StartDate = '2026-12-02', @EndDate = '2026-12-02', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = @Past, @AllParishes = 1;
INSERT INTO @Case VALUES (N'2 update: a diocese event from the Parish portal, the own parish event, without Read/Write', N'0, 1, 0; title Parish Live, UpdatedBy set',
    CONCAT((SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R), N'; title ', (SELECT Title FROM dbo.ChurchEvent WHERE Id = @Parish1),
           CASE WHEN (SELECT UpdatedBy FROM dbo.ChurchEvent WHERE Id = @Parish1) = @UAAdmin THEN N', UpdatedBy set' ELSE N', UpdatedBy missing' END));

-- 11 calendar, Diocese portal, December 2026.
DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @FromDate = '2026-12-01', @ToDate = '2026-12-31';
INSERT INTO @Case VALUES (N'11 calendar December, weekly event: one row per Wednesday, with its times', N'2026-12-02,2026-12-09,2026-12-16,2026-12-23,2026-12-30 18:00-20:00',
    CONCAT((SELECT STRING_AGG(OccurrenceStart, N',') WITHIN GROUP (ORDER BY OccurrenceStart) FROM @Cal WHERE EventId = @Weekly), N' ', (SELECT MIN(CONCAT(TimeFrom, N'-', TimeTo)) FROM @Cal WHERE EventId = @Weekly)));
INSERT INTO @Case VALUES (N'11 calendar December, monthly event on the 31st', N'2026-12-31', (SELECT STRING_AGG(OccurrenceStart, N',') FROM @Cal WHERE EventId = @Monthly));
INSERT INTO @Case VALUES (N'11 calendar December, draft and not yet published (reader)', N'0', (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM @Cal WHERE Title IN (N'Draft Event', N'Future Publish')));
INSERT INTO @Case VALUES (N'11 calendar order: start day, then time', N'ordered',
    CASE WHEN EXISTS (SELECT 1 FROM (SELECT OccurrenceStart, LAG(OccurrenceStart) OVER (ORDER BY (SELECT NULL)) AS Prev FROM @Cal) AS x WHERE x.Prev > x.OccurrenceStart) THEN N'not ordered' ELSE N'ordered' END);

DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @FromDate = '2026-12-01', @ToDate = '2026-12-31';
INSERT INTO @Case VALUES (N'11 calendar December, manager: published outside the publish window shown, draft never', N'Future Publish 1, Draft 0',
    CONCAT(N'Future Publish ', (SELECT COUNT(*) FROM @Cal WHERE Title = N'Future Publish'), N', Draft ', (SELECT COUNT(*) FROM @Cal WHERE Title = N'Draft Event')));

DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @FromDate = '2026-11-01', @ToDate = '2027-01-01';
INSERT INTO @Case VALUES (N'11 calendar 1 November to 1 January (61 days): the monthly event on the 31st skips November', N'2026-12-31',
    (SELECT STRING_AGG(OccurrenceStart, N',') FROM @Cal WHERE EventId = @Monthly));

DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @FromDate = '2026-11-29', @ToDate = '2026-12-05';
INSERT INTO @Case VALUES (N'11 calendar 29 November to 5 December: the three-day event overlapping the range edge, with its length', N'2026-11-27..2026-11-29,2026-12-04..2026-12-06',
    (SELECT STRING_AGG(CONCAT(OccurrenceStart, N'..', OccurrenceEnd), N',') WITHIN GROUP (ORDER BY OccurrenceStart) FROM @Cal WHERE EventId = @Long));

DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @FromDate = '2026-12-01', @ToDate = '2026-12-31', @CategoryId = @Cat2;
INSERT INTO @Case VALUES (N'11 calendar with the category filter', N'only Month End Mass',
    CASE WHEN EXISTS (SELECT 1 FROM @Cal WHERE EventId <> @Monthly) OR NOT EXISTS (SELECT 1 FROM @Cal) THEN N'other rows' ELSE N'only Month End Mass' END);

-- The targeting of the calendar in the Parish portal.
DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @FromDate = '2026-12-01', @ToDate = '2026-12-31';
INSERT INTO @Case VALUES (N'11 calendar Parish A role 7: the targeted weekly event (5 rows, IsDiocese) and the own parish event', N'weekly 5 diocese, parish event 1',
    CONCAT(N'weekly ', (SELECT COUNT(*) FROM @Cal WHERE EventId = @Weekly AND IsDiocese = 1), N' diocese, parish event ', (SELECT COUNT(*) FROM @Cal WHERE EventId = @Parish1)));
DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @FromDate = '2026-12-01', @ToDate = '2026-12-31';
INSERT INTO @Case VALUES (N'11 calendar Parish B role 7: not the event targeted at parish A; the all-parish events yes', N'weekly 0, monthly 1',
    CONCAT(N'weekly ', (SELECT COUNT(*) FROM @Cal WHERE EventId = @Weekly), N', monthly ', (SELECT COUNT(*) FROM @Cal WHERE EventId = @Monthly)));
DELETE FROM @Cal;
INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @FromDate = '2026-12-01', @ToDate = '2026-12-31';
INSERT INTO @Case VALUES (N'11 calendar Parish A role 1 (Read/Write): not the event for role 7', N'0', (SELECT CAST(COUNT(*) AS nvarchar(10)) FROM @Cal WHERE EventId = @Weekly));

-- 4 get by id with the related events (same category, visible, live, upcoming; not itself, not a past one).
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'Related Soon',
    @StartDate = '2026-12-20', @EndDate = '2026-12-20', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = @Past, @AllParishes = 1;
SELECT @Rel1 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 1, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @CategoryId = @Cat1, @Title = N'Related Past',
    @StartDate = '2025-12-20', @EndDate = '2025-12-20', @ShortDescription = N'S', @Description = N'', @Status = 2, @PublishAt = '2025-01-01', @AllParishes = 1;
SELECT @Past1 = Result FROM @R;
-- Action 4 answers six result sets of different shapes, which INSERT ... EXEC cannot capture: the related rule is checked here with the procedure's own predicates, and
-- e2e-events.ps1 reads the related list through the API.
INSERT INTO @Case VALUES (N'4 related of the weekly event (Diocese reader): Related Soon and Weekend Retreat, not itself, not the past one', N'Related Soon, Weekend Retreat',
    (SELECT STRING_AGG(Title, N', ') WITHIN GROUP (ORDER BY StartDate DESC) FROM dbo.ChurchEvent
     WHERE CategoryId = @Cat1 AND DioceseId = @D AND LastDate >= @Today AND IsDeleted = 0 AND Id <> @Weekly AND ParishId IS NULL AND Status = 2 AND PublishAt <= @Now
       AND (ExpiresAt IS NULL OR ExpiresAt > @Now)));

-- 5 list with the When filter (Diocese manager): upcoming has the weekly event, not the past one; past has the past one only.
-- Action 5 answers two result sets (the page and the count): the When rule (LastDate against today) is checked here, the list itself through the API (e2e-events.ps1).
INSERT INTO @Case VALUES (N'5 When filter (upcoming / past): the past event only in past', N'upcoming 0, past 1',
    CONCAT(N'upcoming ', (SELECT COUNT(*) FROM dbo.ChurchEvent WHERE Id = @Past1 AND LastDate >= @Today), N', past ', (SELECT COUNT(*) FROM dbo.ChurchEvent WHERE Id = @Past1 AND LastDate < @Today)));

-- 7 add file: a flyer, then a second flyer replaces it; a 21st gallery image is refused.
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @Kind = 2,
    @OriginalName = N'f1.pdf', @StoredName = N'chk161-f1.pdf', @ContentType = N'application/pdf', @SizeBytes = 10;
SELECT @Flyer1 = Result FROM @R;
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @Kind = 2,
    @OriginalName = N'f2.png', @StoredName = N'chk161-f2.png', @ContentType = N'image/png', @SizeBytes = 10;
SELECT @Flyer2 = Result FROM @R;
INSERT INTO @Case VALUES (N'7 a second flyer replaces the first in the same call', N'> 0, previous chk161-f1.pdf, 1 flyer row',
    CONCAT(CASE WHEN @Flyer2 > 0 AND @Flyer1 > 0 THEN N'> 0' ELSE CAST(@Flyer2 AS nvarchar(20)) END, N', previous ', (SELECT ISNULL(PreviousStoredName, N'NULL') FROM @R), N', ',
           (SELECT COUNT(*) FROM dbo.ChurchEventFile WHERE ChurchEventId = @Weekly AND Kind = 2), N' flyer row'));
DECLARE @n int = 1;
WHILE @n <= 20
BEGIN
    INSERT INTO dbo.ChurchEventFile (ChurchEventId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder) VALUES (@Weekly, 1, N'g.png', CONCAT(N'chk161-g', @n, N'.png'), N'image/png', 1, @n);
    SET @n += 1;
END
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 7, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @Kind = 1,
    @OriginalName = N'g.png', @StoredName = N'chk161-g21.png', @ContentType = N'image/png', @SizeBytes = 10;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 7, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @EventId = @Weekly, @Kind = 1,
    @OriginalName = N'g.png', @StoredName = N'chk161-g22.png', @ContentType = N'image/png', @SizeBytes = 10;
INSERT INTO @Case VALUES (N'7 a 21st gallery image; a file on a diocese event from the Parish portal', N'-8, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

-- 9 file info as the visibility probe; 10 banner; 8 remove file.
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @OriginalName = N'b.png', @StoredName = N'chk161-b1.png';
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @OriginalName = N'b.jpg', @StoredName = N'chk161-b2.jpg';
INSERT INTO @Case VALUES (N'10 set banner, then replace it', N'1 NULL, 1 chk161-b1.png', (SELECT STRING_AGG(CONCAT(Result, N' ', ISNULL(PreviousStoredName, N'NULL')), N', ') FROM @R));
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_ChurchEvent_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @EventId = @Weekly, @FileId = @Flyer2;
INSERT INTO @Case SELECT N'9 the flyer of the targeted event, parish A role 7', N'chk161-f2.png image/png', ISNULL((SELECT CONCAT(StoredName, N' ', ContentType) FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_ChurchEvent_Manage @ActionId = 9, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 0, @EventId = @Weekly;
INSERT INTO @Case SELECT N'9 the banner of the targeted event, parish B role 7', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_ChurchEvent_Manage @ActionId = 9, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @EventId = @Weekly;
INSERT INTO @Case SELECT N'9 the banner, Diocese portal reader (live event)', N'chk161-b2.jpg image/jpeg', ISNULL((SELECT CONCAT(StoredName, N' ', ContentType) FROM @F), N'no row');
DELETE FROM @F; INSERT INTO @F EXEC dbo.usp_ChurchEvent_Manage @ActionId = 9, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 0, @EventId = @Draft;
INSERT INTO @Case SELECT N'9 a draft, Diocese portal reader', N'no row', ISNULL((SELECT StoredName FROM @F), N'no row');
DELETE FROM @R;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @FileId = @Flyer2;
INSERT INTO @R (Result, StoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 8, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly, @FileId = @Flyer2;
INSERT INTO @Case VALUES (N'8 remove the flyer, then again', N'1 chk161-f2.png, 0 NULL', (SELECT STRING_AGG(CONCAT(Result, N' ', ISNULL(StoredName, N'NULL')), N', ') FROM @R));
DELETE FROM @R;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly;
INSERT INTO @R (Result, PreviousStoredName) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 10, @DioceseId = @D, @CallerId = @UDiocese, @CanManage = 1, @EventId = @Weekly;
INSERT INTO @Case VALUES (N'10 remove the banner, then again', N'1 chk161-b2.jpg, 0 NULL', (SELECT STRING_AGG(CONCAT(Result, N' ', ISNULL(PreviousStoredName, N'NULL')), N', ') FROM @R));

-- 3 delete
DELETE FROM @R;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PB, @CallerId = @UBStaff, @CanManage = 1, @Id = @Parish1;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Parish1;
INSERT INTO @R (Result) EXEC dbo.usp_ChurchEvent_Manage @ActionId = 3, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @Id = @Parish1;
INSERT INTO @Case VALUES (N'3 delete from parish B, from parish A, again', N'0, 1, 0', (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @R));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 2: Diocese.usp_SupportData_Manage node 7 (and node 6 still served)
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @S TABLE (Result int);
DECLARE @Cat int;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 7, @Name = N'  CHK161 Category  ', @CreatedBy = @UDiocese;
SELECT @Cat = Result FROM @S;
INSERT INTO @Case VALUES (N'SupportData 7 insert', N'> 0, trimmed', CONCAT(CASE WHEN @Cat > 0 THEN N'> 0' ELSE CAST(@Cat AS nvarchar(20)) END, CASE WHEN (SELECT Name FROM dbo.ChurchEventCategory WHERE Id = @Cat) = N'CHK161 Category' THEN N', trimmed' ELSE N', not trimmed' END));
DELETE FROM @S;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 1, @DioceseId = @D, @SupportDataId = 7, @Name = N'Youth', @CreatedBy = @UDiocese;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 7, @Id = @Cat1, @Name = N'Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @OtherD, @SupportDataId = 7, @Id = @Cat, @Name = N'Renamed', @UpdatedBy = @UDiocese;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 2, @DioceseId = @D, @SupportDataId = 7, @Id = @Cat, @Name = N'CHK161 Renamed', @UpdatedBy = @UDiocese;
UPDATE dbo.ChurchEvent SET CategoryId = @Cat WHERE Id = @Draft;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 7, @Id = @Cat, @UpdatedBy = @UDiocese;
UPDATE dbo.ChurchEvent SET CategoryId = @Cat1 WHERE Id = @Draft;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 7, @Id = @Cat, @UpdatedBy = @UDiocese;
INSERT INTO @S EXEC Diocese.usp_SupportData_Manage @ActionId = 3, @DioceseId = @D, @SupportDataId = 7, @Id = @Cat1, @UpdatedBy = @UDiocese;
INSERT INTO @Case VALUES (N'SupportData 7: system name, rename system, rename from another diocese, rename, delete in use, delete, delete system', N'-1, -2, 0, 1, -4, 1, -2',
    (SELECT STRING_AGG(CAST(Result AS nvarchar(10)), N', ') FROM @S));
DECLARE @SL TABLE (Id int, Name nvarchar(100), EducationLevelId int NULL, EducationLevelName nvarchar(50) NULL, IsSystem bit, InUse bit);
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 7, @Id = @Cat1;
DECLARE @Node7Row nvarchar(120) = (SELECT TOP (1) CONCAT(Name, N' ', CAST(IsSystem AS int)) FROM @SL);
DELETE FROM @SL;
INSERT INTO @SL EXEC Diocese.usp_SupportData_Manage @ActionId = 4, @DioceseId = @D, @SupportDataId = 6, @Id = 1;
INSERT INTO @Case VALUES (N'SupportData 4 get: node 7 system row Diocesan, node 6 still served from dbo.NewsCategory', N'Diocesan 1, node 6 1 row',
    CONCAT(@Node7Row, N', node 6 ', (SELECT COUNT(*) FROM @SL AS s INNER JOIN dbo.NewsCategory AS c ON c.Id = s.Id AND c.Name = s.Name), N' row'));

------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
-- Part 3: plan check at 100,000 events
------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
DECLARE @Parishes TABLE (No int IDENTITY (0, 1) PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Parishes (Id) VALUES (@PA);
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile)
OUTPUT inserted.Id INTO @Parishes (Id)
SELECT TOP (99) @D, CONCAT(N'CHK161P', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), CONCAT(N'CHK161 Plan Parish ', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))), N'P', '2000-01-01', '2000-01-01', N'1', N'C', N'1', 1, N'1'
FROM sys.all_objects;

DECLARE @Categories TABLE (No int IDENTITY (0, 1) PRIMARY KEY, Id int NOT NULL);
INSERT INTO @Categories (Id) SELECT Id FROM dbo.ChurchEventCategory WHERE DioceseId IS NULL AND IsDeleted = 0 ORDER BY Id;

;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b),
d AS (SELECT n.i, DATEADD(DAY, (n.i % 3650) - 1825, @Today) AS StartDate, CASE WHEN n.i % 10 = 0 THEN 1 WHEN n.i % 15 = 0 THEN 2 ELSE 0 END AS Recurrence FROM n)
INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, Recurrence, RecurrenceUntil, ShortDescription, Description, Status, PublishAt,
                             IsFeatured, AllParishes, CreatedBy)
SELECT @D,
       CASE WHEN d.i <= 40000 THEN NULL WHEN d.i <= 70000 THEN @PA ELSE (SELECT p.Id FROM @Parishes AS p WHERE p.No = 1 + d.i % 99) END,
       (SELECT c.Id FROM @Categories AS c WHERE c.No = d.i % 6), CONCAT(N'Event ', d.i), d.StartDate, DATEADD(DAY, d.i % 3, d.StartDate), CASE WHEN d.i % 4 = 0 THEN 1 ELSE 0 END,
       CASE WHEN d.i % 4 = 0 THEN NULL ELSE '18:00' END, CASE WHEN d.i % 4 = 0 THEN NULL ELSE '20:00' END, d.Recurrence,
       CASE d.Recurrence WHEN 1 THEN DATEADD(MONTH, 6, d.StartDate) WHEN 2 THEN DATEADD(MONTH, 12, d.StartDate) END, N'S', N'', 1 + d.i % 3, @Past, CASE WHEN d.i % 10 = 0 THEN 1 ELSE 0 END,
       CASE WHEN d.i <= 20000 THEN 1 ELSE 0 END, @UDiocese
FROM d;

INSERT INTO dbo.ChurchEventParish (ChurchEventId, ParishId)
SELECT x.Id, p.Id
FROM dbo.ChurchEvent AS x
INNER JOIN @Parishes AS p ON p.No = x.Id % 100
WHERE x.DioceseId = @D AND x.ParishId IS NULL AND x.AllParishes = 0 AND x.Title LIKE N'Event %';

INSERT INTO dbo.ChurchEventRole (ChurchEventId, RoleId)
SELECT x.Id, 7 FROM dbo.ChurchEvent AS x WHERE x.DioceseId = @D AND x.Title LIKE N'Event %' AND x.Id % 3 = 0;

UPDATE STATISTICS dbo.ChurchEvent;
UPDATE STATISTICS dbo.ChurchEventParish;
UPDATE STATISTICS dbo.ChurchEventRole;

DECLARE @Timing TABLE (No int IDENTITY (1, 1), CallName nvarchar(200), Ms int, Reads bigint, CalendarRows int NULL);
DECLARE @T0 datetime2(7), @R0 bigint, @Warm int = 0, @Rows int;
DECLARE @P50 int = (SELECT Id FROM @Parishes WHERE No = 50);
DECLARE @MonthFrom date = DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1);
DECLARE @MonthTo62 date = DATEADD(DAY, 62, @MonthFrom);
DECLARE @GridFrom date = DATEADD(DAY, -6, @MonthFrom), @GridTo date = DATEADD(DAY, 41, DATEADD(DAY, -6, @MonthFrom));
DECLARE @Sample int = (SELECT MIN(Id) FROM dbo.ChurchEvent WHERE DioceseId = @D AND ParishId IS NULL AND Status = 2 AND Title LIKE N'Event %' AND LastDate >= @Today);

-- Each call runs twice; the second (steady state, compiled) is measured.
WHILE @Warm < 2
BEGIN
    DELETE FROM @Timing;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, page 1 (40,000 diocese events)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 1, @PageSize = 10, @When = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, upcoming, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @PageNumber = 2000, @PageSize = 10, @SortBy = N'title';
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read/Write, page 2000 by title', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @Search = N'Event 1', @IsFeatured = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Diocese Read Only, search and featured filter', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read/Write, all sources, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @PageNumber = 1, @PageSize = 10, @When = 1;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List Parish A Read Only role 7, upcoming, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 5, @DioceseId = @D, @ParishId = @P50, @CallerId = @UBStaff, @CanManage = 1, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'List another parish (303 own events) Read/Write, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    DELETE FROM @Cal;
    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 1, @FromDate = @GridFrom, @ToDate = @GridTo;
    SET @Rows = @@ROWCOUNT;
    INSERT INTO @Timing SELECT N'Calendar Diocese Read/Write, the 42-day month grid of this month', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0, @Rows FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    DELETE FROM @Cal;
    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @FromDate = @GridFrom, @ToDate = @GridTo;
    SET @Rows = @@ROWCOUNT;
    INSERT INTO @Timing SELECT N'Calendar Diocese reader (Diocese Calendar user), month grid', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0, @Rows FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    DELETE FROM @Cal;
    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = NULL, @CallerId = @UDiocese, @CanManage = 0, @FromDate = @MonthFrom, @ToDate = @MonthTo62;
    SET @Rows = @@ROWCOUNT;
    INSERT INTO @Timing SELECT N'Calendar Diocese reader, the longest range (62 days)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0, @Rows FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    DELETE FROM @Cal;
    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @FromDate = @GridFrom, @ToDate = @GridTo;
    SET @Rows = @@ROWCOUNT;
    INSERT INTO @Timing SELECT N'Calendar Parish A Read Only role 7, month grid (own + targeted + all-parish)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0, @Rows FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    DELETE FROM @Cal;
    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    INSERT INTO @Cal EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAAdmin, @CanManage = 1, @FromDate = @GridFrom, @ToDate = @GridTo, @CategoryId = @Cat2;
    SET @Rows = @@ROWCOUNT;
    INSERT INTO @Timing SELECT N'Calendar Parish A Read/Write, month grid, one category', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0, @Rows FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 4, @DioceseId = @D, @ParishId = @PA, @CallerId = @UAStaff, @CanManage = 0, @Id = @Sample;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'Get by id with related events (parish A reader)', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SELECT @T0 = SYSDATETIME(), @R0 = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
    EXEC Diocese.usp_SupportData_Manage @ActionId = 5, @DioceseId = @D, @SupportDataId = 7, @PageNumber = 1, @PageSize = 10;
    INSERT INTO @Timing (CallName, Ms, Reads) SELECT N'SupportData node 7 list, page 1', DATEDIFF(MILLISECOND, @T0, SYSDATETIME()), logical_reads - @R0 FROM sys.dm_exec_requests WHERE session_id = @@SPID;

    SET @Warm += 1;
END

SELECT No, CaseName, Expected, Actual, CASE WHEN Expected = Actual THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Case ORDER BY No;
SELECT No, CallName, Ms, Reads, CalendarRows FROM @Timing ORDER BY No;
SELECT (SELECT COUNT(*) FROM dbo.ChurchEvent WHERE DioceseId = @D) AS EventRows,
       (SELECT COUNT(*) FROM dbo.ChurchEvent WHERE DioceseId = @D AND Recurrence > 0) AS RecurringRows,
       (SELECT COUNT(*) FROM dbo.ChurchEventParish AS ep INNER JOIN dbo.ChurchEvent AS x ON x.Id = ep.ChurchEventId WHERE x.DioceseId = @D) AS TargetRows,
       (SELECT COUNT(*) FROM dbo.ChurchEventRole AS er INNER JOIN dbo.ChurchEvent AS x ON x.Id = er.ChurchEventId WHERE x.DioceseId = @D) AS RoleRows;
DECLARE @Failed int = (SELECT COUNT(*) FROM @Case WHERE Expected <> Actual OR Actual IS NULL);

ROLLBACK TRANSACTION;

-- Unknown action and a calendar range over 62 days (outside the transaction: a THROW under XACT_ABORT dooms a caller's transaction).
DECLARE @UnknownAction nvarchar(20) = N'no error', @LongRange nvarchar(20) = N'no error';
BEGIN TRY
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 12, @DioceseId = 0, @CallerId = 0;
END TRY
BEGIN CATCH
    SET @UnknownAction = CONCAT(N'THROW ', ERROR_NUMBER());
END CATCH
BEGIN TRY
    EXEC dbo.usp_ChurchEvent_Manage @ActionId = 11, @DioceseId = 0, @CallerId = 0, @FromDate = '2026-11-01', @ToDate = '2027-01-03';
END TRY
BEGIN CATCH
    SET @LongRange = CONCAT(N'THROW ', ERROR_NUMBER());
END CATCH
SELECT N'Unknown ActionId 12; calendar range of 63 days' AS CaseName, N'THROW 50001; THROW 50003' AS Expected, CONCAT(@UnknownAction, N'; ', @LongRange) AS Actual,
       CASE WHEN @UnknownAction = N'THROW 50001' AND @LongRange = N'THROW 50003' THEN N'PASS' ELSE N'FAIL' END AS Outcome;
IF @UnknownAction <> N'THROW 50001' OR @LongRange <> N'THROW 50003'
    SET @Failed += 1;

SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Code LIKE N'CHK161%') + (SELECT COUNT(*) FROM dbo.ChurchEvent WHERE Title LIKE N'Event %' AND DioceseId NOT IN (SELECT Id FROM dbo.Diocese)) AS RowsLeftAfterRollback;
IF @Failed > 0
    THROW 50099, 'check_161: at least one case failed.', 1;

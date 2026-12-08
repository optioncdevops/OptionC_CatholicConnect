-- The Parish Calendar (owner request 2026-12-07, document "Parish Calendar"): the menu "Liturgy Calendar" (feature 58) becomes "Parish Calendar" and shows
-- everything the parish has on a date, colour coded by category, with its own items added from the calendar ("Add Item"). The category "Parish Events" is
-- seeded inactive (not needed now, owner request); the readings of the Acutis portal stay on the calendar as "Liturgical Celebrations".
--
-- Tables
--   Parish.CalendarCategory   the 16 categories of the document (Id 1 to 16 in the document's order): the name, the colour tone of the calendar (a tone name of
--                             the shared MonthCalendar), the sort order and IsActive (1 Parish Events is inactive). Seeded here; a re-run keeps IsActive.
--   Parish.CalendarItem       one item of the parish: the category, the title, the description, the location, the celebrant or coordinator, the target
--                             audience, IsAllDay, the start and end (datetime2(0); an all-day item is stored from 00:00:00 of its first day to 23:59:59 of
--                             its last), the recurrence (0 none, 1 daily, 2 weekly, 3 monthly, 4 yearly) with an optional last day, the reminder (minutes
--                             before the start; stored, nothing is sent yet), the status (the activity statuses: 1 Planned, 2 Pending, 3 In Progress,
--                             4 Completed, 5 Postponed, 6 Canceled); soft delete, audit. A single item spans at most 31 days; a recurring item starts and ends
--                             on the same day.
--
-- Parish.usp_ParishCalendar_Manage, @ActionId in ascending order with no gaps; @ParishId is the signed-in parish:
--   1 = insert (DefaultNumber.One)   Result: the new Id, or 0 the parish is gone, -5 the category is not an active one, -98 another single item of the parish at
--                                    the same location overlaps the time (the schedule conflict of the document; recurring items are not compared)
--   2 = update (Two)                 Result: 1, 0 (not a live item of the parish), -5, -98 (the row itself excluded)
--   3 = delete (Three)               soft delete; Result: 1, 0
--   4 = get by id (Four)             the item with its category name, or no row
--   5 = calendar (Five)              every entry of the parish whose day falls in [@FromDate, @ToDate] (the API allows at most 62 days), one row per day of a
--                                    recurring item, per mass time and per reading: SourceKind (1 calendar item, 2 activity, 3 meeting, 4 worship service,
--                                    5 rehearsal, 6 mass schedule, 7 liturgy reading), SourceId, CategoryId, Title, StartDate, EndDate, StartTime and EndTime
--                                    (NULL for an all-day entry), Location, Coordinator, GroupName, Notes, Status. The categories of the other sources:
--                                    activities of the church 2 Parish Activities, of a council 7 Ministry Activities, of an association 9, of a community 10,
--                                    of a base community 11, of a program 12; meetings of a council 8 Council Meetings, of an association 9, of a community 10;
--                                    worship services 5; rehearsals 7; the mass schedule of the parish and its mission parishes 4 Mass Schedule & Timings; the
--                                    readings 3 Liturgical Celebrations. The range is bounded, so the rows are not paged (a month holds a few hundred rows).
--   6 = options (Six)                the active categories (Id, Name, Tone) by sort order (a fixed list of 15, unpaged)
-- Depends on: 040 (ParishAcutis.LiturgyReading), 062 (dbo.Parish.MainParishId), 084, 085, 086, 089, 091, 100 (Parish.vw_Ministry). Safe to run more than once.
-- Run with sqlcmd -I.
-- Menu: Parish.ModuleFeature 58 gets the title "Parish Calendar" and the route /parish-calendar (the id and the rights stay). Re-running 054 or 148 puts the old
--   title and route back; run this script again after them.
-- Indexes: IX_CalendarItem_Range (single items by first day), IX_CalendarItem_Recurring (the few recurring items), IX_Rehearsal_Date (new: the rehearsals of a
--   date range); the other sources use IX_Activity_Calendar, IX_Meeting_List, IX_WorshipService_List, IX_MassSchedule_ParishId, IX_Parish_MainParishId and
--   UX_LiturgyReading_LiturgyDate. FK_CalendarItem_Category has no index of its own on purpose: the 16 categories are seeded, never deleted, and no read
--   goes from a category to its items (every read starts at ParishId, the lead key of both filtered indexes). The recurring expansion applies DATEDIFF, DAY
--   and MONTH to StartDate as residual predicates after the seek of IX_CalendarItem_Recurring (a weekly or monthly match cannot be a range); the rows it
--   reads are only the parish's recurring items, as the plan check below shows.
-- Plan check (2026-12-07, dev, Source/Tests/Database/Parish/parish-calendar/db-plan-753-parish-calendar.sql: 100,000 single items of one parish over ten years
--   and 200 recurring items, inserted and rolled back): a 42-day grid returns 3,614 rows with 29 reads on Parish.CalendarItem (both filtered indexes seeked),
--   3 each on the other sources, 203 ms warm (about 1 s with the first compile); the location-conflict insert 13 reads. Row checks: db-test-753 (31 + 1 Pass).

IF OBJECT_ID(N'Parish.CalendarCategory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CalendarCategory
    (
        Id        tinyint      NOT NULL,
        Name      nvarchar(50) NOT NULL,
        Tone      varchar(20)  NOT NULL,
        SortOrder tinyint      NOT NULL,
        IsActive  bit          NOT NULL CONSTRAINT DF_CalendarCategory_IsActive DEFAULT (1),
        CONSTRAINT PK_CalendarCategory PRIMARY KEY CLUSTERED (Id)
    );
    CREATE UNIQUE INDEX UX_CalendarCategory_Name ON Parish.CalendarCategory (Name);
END
GO

MERGE Parish.CalendarCategory AS target
USING (VALUES
    (1,  N'Parish Events',              'primary', 1,  0),
    (2,  N'Parish Activities',          'info',    2,  1),
    (3,  N'Liturgical Celebrations',    'primary', 3,  1),
    (4,  N'Mass Schedule & Timings',    'warning', 4,  1),
    (5,  N'Worship Services',           'indigo',  5,  1),
    (6,  N'Sacramental Celebrations',   'teal',    6,  1),
    (7,  N'Ministry Activities',        'cyan',    7,  1),
    (8,  N'Council Meetings',           'neutral', 8,  1),
    (9,  N'Association Activities',     'orange',  9,  1),
    (10, N'Community Activities',       'lime',    10, 1),
    (11, N'Base Community Activities',  'success', 11, 1),
    (12, N'Parish Programs',            'fuchsia', 12, 1),
    (13, N'Retreats & Recollections',   'rose',    13, 1),
    (14, N'Special Celebrations',       'yellow',  14, 1),
    (15, N'Holidays & Observances',     'danger',  15, 1),
    (16, N'Confession Schedule',        'pink',    16, 1)
) AS source (Id, Name, Tone, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.Tone <> source.Tone OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET Name = source.Name, Tone = source.Tone, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, Tone, SortOrder, IsActive) VALUES (source.Id, source.Name, source.Tone, source.SortOrder, source.IsActive);
GO

IF OBJECT_ID(N'Parish.CalendarItem', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CalendarItem
    (
        Id              int            IDENTITY (1, 1) NOT NULL,
        ParishId        int            NOT NULL,
        CategoryId      tinyint        NOT NULL,
        Title           nvarchar(150)  NOT NULL,
        Description     nvarchar(2000) NULL,
        Location        nvarchar(150)  NULL,
        Coordinator     nvarchar(100)  NULL,
        TargetAudience  nvarchar(100)  NULL,
        IsAllDay        bit            NOT NULL,
        StartsAt        datetime2(0)   NOT NULL,
        EndsAt          datetime2(0)   NOT NULL,
        StartDate       AS CAST(StartsAt AS date) PERSISTED,
        EndDate         AS CAST(EndsAt AS date) PERSISTED,
        Recurrence      tinyint        NOT NULL CONSTRAINT DF_CalendarItem_Recurrence DEFAULT (0),
        RecursUntil     date           NULL,
        ReminderMinutes int            NULL,
        Status          tinyint        NOT NULL CONSTRAINT DF_CalendarItem_Status DEFAULT (1),
        IsDeleted       bit            NOT NULL CONSTRAINT DF_CalendarItem_IsDeleted DEFAULT (0),
        CreatedBy       int            NULL,
        CreatedAt       datetime2(3)   NOT NULL CONSTRAINT DF_CalendarItem_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int            NULL,
        UpdatedAt       datetime2(3)   NULL,
        CONSTRAINT PK_CalendarItem PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CalendarItem_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_CalendarItem_CalendarCategory FOREIGN KEY (CategoryId) REFERENCES Parish.CalendarCategory (Id),
        CONSTRAINT CK_CalendarItem_Times CHECK (EndsAt >= StartsAt AND DATEDIFF(DAY, StartsAt, EndsAt) <= 31),
        CONSTRAINT CK_CalendarItem_Recurrence CHECK (Recurrence BETWEEN 0 AND 4
                                                     AND (Recurrence = 0 OR CAST(EndsAt AS date) = CAST(StartsAt AS date))
                                                     AND (RecursUntil IS NULL OR (Recurrence > 0 AND RecursUntil >= CAST(StartsAt AS date)))),
        CONSTRAINT CK_CalendarItem_Reminder CHECK (ReminderMinutes IS NULL OR ReminderMinutes IN (15, 60, 1440, 10080)),
        CONSTRAINT CK_CalendarItem_Status CHECK (Status BETWEEN 1 AND 6)
    );
    CREATE INDEX IX_CalendarItem_Range ON Parish.CalendarItem (ParishId, StartDate) INCLUDE (EndDate, CategoryId, Title, IsAllDay, StartsAt, EndsAt, Location, Coordinator, Status)
        WHERE IsDeleted = 0 AND Recurrence = 0;
    CREATE INDEX IX_CalendarItem_Recurring ON Parish.CalendarItem (ParishId, StartDate) INCLUDE (Recurrence, RecursUntil, CategoryId, Title, IsAllDay, StartsAt, EndsAt, Location, Coordinator, Status)
        WHERE IsDeleted = 0 AND Recurrence > 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rehearsal_Date' AND object_id = OBJECT_ID(N'Parish.Rehearsal'))
    CREATE INDEX IX_Rehearsal_Date ON Parish.Rehearsal (RehearsalDate) INCLUDE (ServiceId, Title, StartsAt, EndsAt, StatusId) WHERE IsDeleted = 0;
GO

UPDATE Parish.ModuleFeature
SET Title = N'Parish Calendar', RoutePath = N'/parish-calendar'
WHERE Id = 58 AND (Title <> N'Parish Calendar' OR RoutePath <> N'/parish-calendar');
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishCalendar_Manage
    @ActionId        int,
    @ParishId        int,
    @Id              int            = NULL,
    @CategoryId      tinyint        = NULL,
    @Title           nvarchar(150)  = NULL,
    @Description     nvarchar(2000) = NULL,
    @Location        nvarchar(150)  = NULL,
    @Coordinator     nvarchar(100)  = NULL,
    @TargetAudience  nvarchar(100)  = NULL,
    @IsAllDay        bit            = NULL,
    @StartsAt        datetime2(0)   = NULL,
    @EndsAt          datetime2(0)   = NULL,
    @Recurrence      tinyint        = NULL,
    @RecursUntil     date           = NULL,
    @ReminderMinutes int            = NULL,
    @Status          tinyint        = NULL,
    @FromDate        date           = NULL,
    @ToDate          date           = NULL,
    @CreatedBy       int            = NULL,
    @UpdatedBy       int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.CalendarItem WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Parish.CalendarCategory WHERE Id = @CategoryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        -- An all-day item covers its days from the first second to the last.
        IF @IsAllDay = 1
        BEGIN
            SET @StartsAt = CAST(CAST(@StartsAt AS date) AS datetime2(0));
            SET @EndsAt = DATEADD(SECOND, 86399, CAST(CAST(@EndsAt AS date) AS datetime2(0)));
        END

        IF @Recurrence = 0
            SET @RecursUntil = NULL;

        -- The schedule conflict: another single item of the parish at the same location in the same time.
        IF @Recurrence = 0 AND @Location IS NOT NULL
           AND EXISTS (SELECT 1 FROM Parish.CalendarItem
                       WHERE ParishId = @ParishId AND IsDeleted = 0 AND Recurrence = 0 AND Location = @Location
                         AND StartDate >= DATEADD(DAY, -31, CAST(@StartsAt AS date)) AND StartDate <= CAST(@EndsAt AS date)
                         AND StartsAt < @EndsAt AND EndsAt > @StartsAt
                         AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.CalendarItem (ParishId, CategoryId, Title, Description, Location, Coordinator, TargetAudience, IsAllDay, StartsAt, EndsAt, Recurrence,
                                             RecursUntil, ReminderMinutes, Status, CreatedBy)
            VALUES (@ParishId, @CategoryId, @Title, @Description, @Location, @Coordinator, @TargetAudience, @IsAllDay, @StartsAt, @EndsAt, @Recurrence,
                    @RecursUntil, @ReminderMinutes, @Status, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.CalendarItem
        SET CategoryId = @CategoryId, Title = @Title, Description = @Description, Location = @Location, Coordinator = @Coordinator,
            TargetAudience = @TargetAudience, IsAllDay = @IsAllDay, StartsAt = @StartsAt, EndsAt = @EndsAt, Recurrence = @Recurrence,
            RecursUntil = @RecursUntil, ReminderMinutes = @ReminderMinutes, Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CalendarItem
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT i.Id, i.CategoryId, c.Name AS CategoryName, i.Title, i.Description, i.Location, i.Coordinator, i.TargetAudience, i.IsAllDay, i.StartsAt, i.EndsAt,
               i.Recurrence, i.RecursUntil, i.ReminderMinutes, i.Status
        FROM Parish.CalendarItem AS i
             INNER JOIN Parish.CalendarCategory AS c ON c.Id = i.CategoryId
        WHERE i.Id = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        -- The days of the range (at most 62; 64 numbers are generated): the day, the weekday (1 Monday to 7 Sunday, the Parish.MassDay ids, independent of
        -- DATEFIRST because 1900-01-01 was a Monday), the day of the month and the month.
        CREATE TABLE #Day (D date NOT NULL PRIMARY KEY, WeekdayId tinyint NOT NULL, MonthDay tinyint NOT NULL, MonthNo tinyint NOT NULL);
        INSERT INTO #Day (D, WeekdayId, MonthDay, MonthNo)
        SELECT x.D, DATEDIFF(DAY, '19000101', x.D) % 7 + 1, DAY(x.D), MONTH(x.D)
        FROM (SELECT TOP (DATEDIFF(DAY, @FromDate, @ToDate) + 1) DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @FromDate) AS D
              FROM (VALUES (0), (0), (0), (0), (0), (0), (0), (0)) AS a (n) CROSS JOIN (VALUES (0), (0), (0), (0), (0), (0), (0), (0)) AS b (n)) AS x;

        DECLARE @FromStart datetime2(0) = CAST(@FromDate AS datetime2(0));
        DECLARE @ToEnd datetime2(0) = DATEADD(DAY, 1, CAST(@ToDate AS datetime2(0)));
        DECLARE @SpanStart date = DATEADD(DAY, -31, @FromDate);

        SELECT e.SourceKind, e.SourceId, e.CategoryId, e.Title, e.StartDate, e.EndDate, e.StartTime, e.EndTime, e.Location, e.Coordinator, e.GroupName, e.Notes, e.Status
        FROM (
            -- 1 single calendar items that overlap the range (an item spans at most 31 days)
            SELECT CAST(1 AS tinyint) AS SourceKind, i.Id AS SourceId, i.CategoryId, i.Title, i.StartDate, i.EndDate,
                   CASE WHEN i.IsAllDay = 0 THEN CAST(i.StartsAt AS time(0)) END AS StartTime, CASE WHEN i.IsAllDay = 0 THEN CAST(i.EndsAt AS time(0)) END AS EndTime,
                   i.Location, i.Coordinator, CAST(NULL AS nvarchar(150)) AS GroupName, CAST(NULL AS nvarchar(200)) AS Notes, i.Status
            FROM Parish.CalendarItem AS i
            WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.Recurrence = 0 AND i.StartDate >= @SpanStart AND i.StartDate <= @ToDate AND i.EndDate >= @FromDate

            UNION ALL
            -- 1 recurring calendar items: one row per day of the range the rule hits
            SELECT 1, i.Id, i.CategoryId, i.Title, d.D, d.D,
                   CASE WHEN i.IsAllDay = 0 THEN CAST(i.StartsAt AS time(0)) END, CASE WHEN i.IsAllDay = 0 THEN CAST(i.EndsAt AS time(0)) END,
                   i.Location, i.Coordinator, NULL, NULL, i.Status
            FROM Parish.CalendarItem AS i
                 INNER JOIN #Day AS d ON d.D >= i.StartDate AND (i.RecursUntil IS NULL OR d.D <= i.RecursUntil)
                                    AND (i.Recurrence = 1
                                         OR (i.Recurrence = 2 AND d.WeekdayId = DATEDIFF(DAY, '19000101', i.StartDate) % 7 + 1)
                                         OR (i.Recurrence = 3 AND d.MonthDay = DAY(i.StartDate))
                                         OR (i.Recurrence = 4 AND d.MonthDay = DAY(i.StartDate) AND d.MonthNo = MONTH(i.StartDate)))
            WHERE i.ParishId = @ParishId AND i.IsDeleted = 0 AND i.Recurrence > 0 AND i.StartDate <= @ToDate AND (i.RecursUntil IS NULL OR i.RecursUntil >= @FromDate)

            UNION ALL
            -- 2 activities of every kind (the parent must be live, as on the Activities calendar)
            SELECT 2, a.Id, CAST(CASE a.ParentKind WHEN 0 THEN 2 WHEN 1 THEN 9 WHEN 2 THEN 7 WHEN 4 THEN 10 WHEN 5 THEN 11 ELSE 12 END AS tinyint), a.Title,
                   a.StartDate, a.StartDate, CAST(a.StartsAt AS time(0)), NULL, NULL, NULL,
                   CASE a.ParentKind WHEN 0 THEN NULL WHEN 5 THEN b.Name WHEN 6 THEN g.Name ELSE m.Name END, NULL, a.Status
            FROM Parish.Activity AS a
                 LEFT JOIN Parish.vw_Ministry AS m ON a.ParentKind IN (1, 2, 4) AND m.Id = a.ParentId AND m.IsDeleted = 0
                 LEFT JOIN Parish.BaseCommunity AS b ON a.ParentKind = 5 AND b.Id = a.ParentId AND b.IsDeleted = 0
                 LEFT JOIN Parish.ParishProgram AS g ON a.ParentKind = 6 AND g.Id = a.ParentId AND g.IsDeleted = 0
            WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 AND a.StartsAt >= @FromStart AND a.StartsAt < @ToEnd
              AND (a.ParentKind = 0 OR m.Id IS NOT NULL OR b.Id IS NOT NULL OR g.Id IS NOT NULL)

            UNION ALL
            -- 3 meetings of the live councils, associations and communities (a meeting that started more than 31 days before the range is not read)
            SELECT 3, t.Id, CAST(CASE m.Kind WHEN 2 THEN 8 WHEN 1 THEN 9 ELSE 10 END AS tinyint), t.Name,
                   CAST(t.StartsAt AS date), CAST(t.EndsAt AS date), CAST(t.StartsAt AS time(0)), CAST(t.EndsAt AS time(0)), t.Venue, NULL, m.Name, NULL, NULL
            FROM Parish.vw_Ministry AS m
                 INNER JOIN Parish.Meeting AS t ON t.MinistryId = m.Id AND t.IsDeleted = 0
                                               AND t.StartsAt >= CAST(@SpanStart AS datetime2(0)) AND t.StartsAt < @ToEnd AND t.EndsAt >= @FromStart
            WHERE m.ParishId = @ParishId AND m.IsDeleted = 0

            UNION ALL
            -- 4 worship services
            SELECT 4, s.Id, CAST(5 AS tinyint), s.Title, s.ServiceDate, s.ServiceDate, s.StartsAt, s.EndsAt, s.Place, NULL, NULL, NULL, NULL
            FROM Parish.WorshipService AS s
            WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.ServiceDate >= @FromDate AND s.ServiceDate <= @ToDate

            UNION ALL
            -- 5 rehearsals of the parish's worship services (status on the activity scale: 1 Not Started none, 2 In Progress 3, 3 Completed 4, 4 Canceled 6)
            SELECT 5, r.Id, CAST(7 AS tinyint), r.Title, r.RehearsalDate, r.RehearsalDate, r.StartsAt, r.EndsAt, s.Place, NULL, s.Title, NULL,
                   CAST(CASE r.StatusId WHEN 2 THEN 3 WHEN 3 THEN 4 WHEN 4 THEN 6 END AS tinyint)
            FROM Parish.Rehearsal AS r
                 INNER JOIN Parish.WorshipService AS s ON s.Id = r.ServiceId AND s.ParishId = @ParishId AND s.IsDeleted = 0
            WHERE r.IsDeleted = 0 AND r.RehearsalDate >= @FromDate AND r.RehearsalDate <= @ToDate

            UNION ALL
            -- 6 the mass schedule of the parish and its live mission parishes: daily every day, weekly on its week days, monthly on its first Tuesday,
            --   Friday or Saturday, a feast or special service on its date; one row per time
            SELECT 6, s.Id, CAST(4 AS tinyint), COALESCE(s.Description, ty.Name), d.D, d.D, t.StartsAt, NULL, pl.Name, NULL, c.Name,
                   CAST(CONCAT(l.Name, N' - ' + t.Note) AS nvarchar(200)), NULL
            FROM dbo.Parish AS c
                 INNER JOIN Parish.MassSchedule AS s ON s.ParishId = c.Id AND s.IsDeleted = 0
                 INNER JOIN Parish.MassType AS ty ON ty.Id = s.TypeId
                 INNER JOIN Parish.MassScheduleTime AS t ON t.ScheduleId = s.Id
                 INNER JOIN Parish.MassPlace AS pl ON pl.Id = t.PlaceId
                 INNER JOIN dbo.Language AS l ON l.Id = t.LanguageId
                 INNER JOIN #Day AS d ON s.TypeId = 1
                                      OR (s.TypeId IN (4, 5) AND d.D = s.ScheduleDate)
                                      OR (s.TypeId IN (2, 3) AND EXISTS (SELECT 1 FROM Parish.MassScheduleDay AS sd
                                                                         WHERE sd.ScheduleId = s.Id
                                                                           AND (sd.DayId = d.WeekdayId
                                                                                OR (sd.DayId = 8 AND d.WeekdayId = 2 AND d.MonthDay <= 7)
                                                                                OR (sd.DayId = 9 AND d.WeekdayId = 5 AND d.MonthDay <= 7)
                                                                                OR (sd.DayId = 10 AND d.WeekdayId = 6 AND d.MonthDay <= 7))))
            WHERE (c.Id = @ParishId OR c.MainParishId = @ParishId) AND c.IsDeleted = 0

            UNION ALL
            -- 7 the readings of the Acutis portal (the same for every parish)
            SELECT 7, r.LiturgyId, CAST(3 AS tinyint), r.LiturgyTitle, r.LiturgyDate, r.LiturgyDate, NULL, NULL, NULL, NULL, NULL, r.DayOfSpecial, NULL
            FROM ParishAcutis.LiturgyReading AS r
            WHERE r.LiturgyDate >= @FromDate AND r.LiturgyDate <= @ToDate AND r.IsDeleted = 0
        ) AS e
        ORDER BY e.StartDate, CASE WHEN e.StartTime IS NULL THEN 0 ELSE 1 END, e.StartTime, e.CategoryId, e.Title, e.SourceKind, e.SourceId;

        DROP TABLE #Day;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT Id, Name, Tone
        FROM Parish.CalendarCategory
        WHERE IsActive = 1
        ORDER BY SortOrder, Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_ParishCalendar_Manage: unknown @ActionId.', 1;
END
GO

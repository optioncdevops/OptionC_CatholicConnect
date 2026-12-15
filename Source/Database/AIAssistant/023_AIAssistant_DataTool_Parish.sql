-- AIAssistant script 023: the nine Parish portal data tools (read only, one procedure each).
-- Depends on: 021, 010.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetPastorMessage
-- ======================================================================================================================================================

-- AI data answers, phase 3: the PARISH portal tools (read only; the shared rules, the result shape, the audit and the functions are in script 075; the parameters and the two result sets are described in script 076). The
-- scope is ONE parish: @ParishId comes from the signed-in user's token and the diocese is read from dbo.Parish, never taken from the caller; a tool never reads another parish.
-- Outcome 2 (Denied) = the user's role has no Read right on the page that shows the same data (fn_DataTool_Right: the parish's own Parish.ModuleRight row, else the default row, of an active feature, fail closed).
--   usp_DataTool_ParishGetPastorMessage      the current pastor message of the parish (Detail = the stored rich text; the service turns it into plain text). Right: Pastor Message (91). Row: Label "Pastor message", OnDate = the UTC
--                                      date of the last change.
--   usp_DataTool_ParishGetParishOverview     the figures of the Dashboard of Parish.usp_Dashboard_Get: mission parishes (34), live families (5), live members that are not archived (6), councils (40), associations (42), communities
--                                      (43), institutions (100); each figure only when the role may read ITS page, as the Dashboard shows it. Right: Dashboard (1). Rows: Label = the figure, Number = the count.
--   usp_DataTool_ParishGetMemberBirthdays    the birthdays of the active members in a period (default month; month and day only, never the year or the age; the rule of Parish.usp_Report_Member 1: live, not archived, active).
--                                      TotalCount = every member with a birthday in the period, WithheldCount = those not named (under 18 or an implausible date of birth), the rows name ADULTS only (Label = name, OnDate = the
--                                      day in the period). Right: Birthday Report (72).
--   usp_DataTool_ParishGetRecentAnnouncements the current announcements the user may see (started, not ended): the parish's own ones (the Admin and Pastor roles see all, any other role the ones it wrote and those for All or
--                                      its role; the audiences Family Head and Ministries Head are not given: fewer rows than the page, never more) and the diocese's ones addressed to the parish level (All, Parish, the role; the Admin
--                                      and Pastor roles also see those addressed to a role, except the Diocese Ministries Head ones). Right: Announcements (21). Rows: Label = title, Detail = the text (first 2000 characters, a diocese
--                                      announcement starts with "Diocese announcement."), OnDate = first day, EndDate = last day. Newest first.
--   usp_DataTool_ParishGetUpcomingEvents     the live parish events and the live diocese events aimed at this parish (all parishes, or this one) whose dates touch the period (default next30) and whose audience roles include a role
--                                      the user holds: Label = title, Detail = time, venue and short text (a diocese event starts with "Diocese event"), OnDate/EndDate, Number = the recurrence. Right: Events (115).
--   usp_DataTool_ParishGetMassSchedule       the live Mass schedule of the parish and of its mission parishes: Label = the church (a mission only), the type and the days, Detail = the times with place and language, OnDate = the
--                                      date of a feast or special service. Right: Mass Schedule (57).
--   usp_DataTool_ParishGetStaffList          the staff of the parish by name and role (not archived), optional @Search = start of a first or last name. Names and roles only; a person under 18 is counted, never named. Right: Staff (7).
--   usp_DataTool_ParishGetFamilyStatistics   the figures of the Family Statistics page for this year, in one call (no argument): families active and inactive now, new this year and in the last 30 days, made inactive,
--                                      transferred out and deleted this year (the same rules as Parish.usp_Report_FamilyStatistics, counted for the whole parish). Counts only. Right: Family Statistics (73). Rows: Label = the figure, Number = the count.
--   usp_DataTool_ParishGetMemberStatistics   the figures of the Member Statistics page in one call (no argument): live members that are not archived, active and inactive, men and women (Parish.Member.Gender 0 and 1), children
--                                      under 18, adults 18 to 64 and 65 and over by the date of birth, new this year and in the last 30 days (the date the member was registered). Counts only, no name, no date of birth. Right: Member
--                                      Statistics (74). Rows: Label = the figure, Number = the count.
-- Depends on 075 and on dbo.Parish, dbo.UserDetails, dbo.UserRole, dbo.Role, Parish.Member, Parish.Family, Parish.Council, Parish.Association, Parish.Community, Parish.Institution, Parish.Staff, Parish.PastorMessage,
-- Parish.MassSchedule, Parish.MassScheduleDay, Parish.MassScheduleTime, Parish.MassType, Parish.MassDay, Parish.MassPlace, dbo.Language, dbo.Announcement, dbo.AnnouncementAudience, dbo.ChurchEvent, dbo.ChurchEventRole,
-- dbo.ChurchEventParish. Safe to run more than once.
-- Plan: every list starts from the parish id (IX_Member_BirthMonthDay, IX_Announcement_Parish, IX_ChurchEvent_Calendar, IX_MassSchedule_ParishId, IX_Staff_List); see Source/Tests/Database/AIAssistant/phase-8-data-tools.
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetPastorMessage
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 91) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        INSERT INTO @Rows (Label, Detail, OnDate)
        SELECT N'Pastor message', pm.Message, CAST(COALESCE(pm.UpdatedAt, pm.CreatedAt) AS date)
        FROM Parish.PastorMessage AS pm
        WHERE pm.ParishId = @ParishId;
        SET @Total = @@ROWCOUNT;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetParishOverview
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetParishOverview
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 1) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        -- one row per figure the role may read; the right of each figure is the right of its own page, as Parish.usp_Dashboard_Get
        INSERT INTO @Rows (Label, Number)
        SELECT t.Label, t.Total
        FROM (SELECT 1 AS Ord, 34 AS FeatureId, N'Mission parishes' AS Label, (SELECT COUNT(1) FROM dbo.Parish AS mp WHERE mp.MainParishId = @ParishId AND mp.IsDeleted = 0) AS Total
              UNION ALL SELECT 2, 5, N'Families', (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0)
              UNION ALL SELECT 3, 6, N'Members', (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0)
              UNION ALL SELECT 4, 40, N'Councils', (SELECT COUNT(1) FROM Parish.Council AS co WHERE co.ParishId = @ParishId AND co.IsDeleted = 0)
              UNION ALL SELECT 5, 42, N'Associations', (SELECT COUNT(1) FROM Parish.Association AS a WHERE a.ParishId = @ParishId AND a.IsDeleted = 0)
              UNION ALL SELECT 6, 43, N'Communities', (SELECT COUNT(1) FROM Parish.Community AS cm WHERE cm.ParishId = @ParishId AND cm.IsDeleted = 0)
              UNION ALL SELECT 7, 100, N'Institutions', (SELECT COUNT(1) FROM Parish.Institution AS i WHERE i.ParishId = @ParishId AND i.IsDeleted = 0)) AS t
        WHERE AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, t.FeatureId) IN (1, 2)
        ORDER BY t.Ord;
        SET @Total = @@ROWCOUNT;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetMemberBirthdays
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetMemberBirthdays
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Withheld int = 0, @Zone nvarchar(50) = NULL, @PeriodStart date = NULL, @PeriodEnd date = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 72) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;
        SELECT @PeriodStart = p.PeriodStart, @PeriodEnd = p.PeriodEnd FROM AIAssistant.fn_DataTool_Period(@Day, @Period, 'month') AS p;

        DECLARE @Window TABLE (Occurs date NOT NULL, MonthDay smallint NOT NULL, PRIMARY KEY (Occurs, MonthDay));
        DECLARE @Hits TABLE (Occurs date NOT NULL, Name nvarchar(201) NULL, IsAdult bit NOT NULL, SortName nvarchar(201) NOT NULL, SortId int NOT NULL);

        INSERT INTO @Window (Occurs, MonthDay)
        SELECT d.Occurs, CONVERT(smallint, DATEPART(month, d.Occurs) * 100 + DATEPART(day, d.Occurs))
        FROM (SELECT TOP (DATEDIFF(DAY, @PeriodStart, @PeriodEnd) + 1) DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @PeriodStart) AS Occurs FROM sys.all_objects) AS d;

        -- in a year that is not a leap year, 29 February (code 229) is celebrated on 28 February
        INSERT INTO @Window (Occurs, MonthDay)
        SELECT w.Occurs, 229 FROM @Window AS w
        WHERE DATEPART(month, w.Occurs) = 2 AND DATEPART(day, w.Occurs) = 28 AND DATEPART(day, EOMONTH(w.Occurs)) = 28;

        -- the rule of Parish.usp_Report_Member 1 (live, not archived, active), forced to the token's parish; the name of a person who is not an adult never leaves this table
        INSERT INTO @Hits (Occurs, Name, IsAdult, SortName, SortId)
        SELECT w.Occurs, CASE WHEN a.IsAdult = 1 THEN m.FirstName + N' ' + m.LastName END, a.IsAdult, m.LastName + N' ' + m.FirstName, m.Id
        FROM @Window AS w
        INNER JOIN Parish.Member AS m ON m.ParishId = @ParishId AND m.BirthMonthDay = w.MonthDay AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1
        CROSS APPLY (SELECT CAST(CASE WHEN m.DateOfBirth > @Day OR m.DateOfBirth < CONVERT(date, '19000101') THEN 0 WHEN DATEADD(YEAR, 18, m.DateOfBirth) <= @Day THEN 1 ELSE 0 END AS bit) AS IsAdult) AS a
        WHERE m.DateOfBirth <= w.Occurs
        OPTION (RECOMPILE);

        SELECT @Total = COUNT(1), @Withheld = ISNULL(SUM(CASE WHEN h.IsAdult = 0 THEN 1 ELSE 0 END), 0) FROM @Hits AS h;

        INSERT INTO @Rows (Label, OnDate)
        SELECT TOP (@Take) h.Name, h.Occurs
        FROM @Hits AS h
        WHERE h.IsAdult = 1
        ORDER BY h.Occurs, h.SortName, h.SortId;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, @Withheld AS WithheldCount, @PeriodStart AS PeriodStart, @PeriodEnd AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetRecentAnnouncements
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetRecentAnnouncements
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 21) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;

        DECLARE @OwnDioceseId int = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
        DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL, IsDiocese bit NOT NULL);

        -- the parish's own announcements (Parish.usp_Announcement_Manage 5, the role and author rule without the Family Head and Ministries Head audiences)
        INSERT INTO @Visible (Id, DateFrom, IsDiocese)
        SELECT a.Id, a.DateFrom, 0
        FROM dbo.Announcement AS a
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 AND a.DateFrom <= @Day AND (a.DateTo IS NULL OR a.DateTo >= @Day)
          AND (@SeesAll = 1 OR a.CreatedBy = @UserId
               OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId IN (-1, @RoleId)))
        OPTION (RECOMPILE);

        -- the diocese's announcements addressed to the parish level (the third branch of the same procedure)
        INSERT INTO @Visible (Id, DateFrom, IsDiocese)
        SELECT a.Id, a.DateFrom, 1
        FROM dbo.Announcement AS a
        WHERE a.DioceseId = @OwnDioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0 AND a.DateFrom <= @Day AND (a.DateTo IS NULL OR a.DateTo >= @Day)
          AND ((@SeesAll = 1 AND EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId <> -5))
               OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId IN (-1, -3, @RoleId)))
        OPTION (RECOMPILE);
        SET @Total = (SELECT COUNT(1) FROM @Visible);

        INSERT INTO @Rows (Label, Detail, OnDate, EndDate)
        SELECT TOP (@Take) a.Title, CASE WHEN v.IsDiocese = 1 THEN N'Diocese announcement. ' ELSE N'' END + LEFT(a.Content, 2000), a.DateFrom, a.DateTo
        FROM @Visible AS v
        INNER JOIN dbo.Announcement AS a ON a.Id = v.Id
        ORDER BY v.DateFrom DESC, v.Id DESC;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetUpcomingEvents
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetUpcomingEvents
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL, @PeriodStart date = NULL, @PeriodEnd date = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 115) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;
        SELECT @PeriodStart = p.PeriodStart, @PeriodEnd = p.PeriodEnd FROM AIAssistant.fn_DataTool_Period(@Day, @Period, 'next30') AS p;

        DECLARE @OwnDioceseId int = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
        DECLARE @Now datetime2(0) = SYSUTCDATETIME();
        DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @UserId AND u.ParishId = @ParishId AND u.IsDeleted = 0
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @UserId AND u.ParishId = @ParishId AND u.IsDeleted = 0;

        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, StartDate date NOT NULL, TimeFrom time(0) NULL);

        -- the parish's own live events with a role match (a manager would also see drafts: the assistant never does)
        INSERT INTO @Visible (Id, StartDate, TimeFrom)
        SELECT e.Id, e.StartDate, e.TimeFrom
        FROM dbo.ChurchEvent AS e
        WHERE e.DioceseId = @OwnDioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0 AND e.Status = 2
          AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
          AND e.LastDate >= @PeriodStart AND e.StartDate <= @PeriodEnd
          AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
               OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        OPTION (RECOMPILE);

        -- the diocese's live events aimed at this parish (all parishes, or this one) with a role match
        INSERT INTO @Visible (Id, StartDate, TimeFrom)
        SELECT e.Id, e.StartDate, e.TimeFrom
        FROM dbo.ChurchEvent AS e
        WHERE e.DioceseId = @OwnDioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0 AND e.Status = 2
          AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
          AND e.LastDate >= @PeriodStart AND e.StartDate <= @PeriodEnd
          AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS cp WHERE cp.ChurchEventId = e.Id AND cp.ParishId = @ParishId))
          AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
               OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        OPTION (RECOMPILE);
        SET @Total = (SELECT COUNT(1) FROM @Visible);

        INSERT INTO @Rows (Label, Detail, OnDate, EndDate, Number)
        SELECT TOP (@Take) e.Title,
               CONCAT_WS(N'; ',
                         CASE WHEN e.ParishId IS NULL THEN N'Diocese event' END,
                         CASE WHEN e.IsAllDay = 1 THEN N'All day' WHEN e.TimeFrom IS NOT NULL THEN N'Time ' + CONVERT(char(5), e.TimeFrom, 108) + ISNULL(N' to ' + CONVERT(char(5), e.TimeTo, 108), N'') END,
                         e.VenueName,
                         CASE e.Recurrence WHEN 1 THEN N'Repeats weekly until ' + CONVERT(char(10), e.RecurrenceUntil, 23) WHEN 2 THEN N'Repeats monthly until ' + CONVERT(char(10), e.RecurrenceUntil, 23) END,
                         e.ShortDescription),
               e.StartDate, e.EndDate, e.Recurrence
        FROM @Visible AS v
        INNER JOIN dbo.ChurchEvent AS e ON e.Id = v.Id
        ORDER BY v.StartDate, v.TimeFrom, e.Id;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, @PeriodStart AS PeriodStart, @PeriodEnd AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetMassSchedule
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetMassSchedule
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 57) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Entries TABLE (Id int NOT NULL PRIMARY KEY, ChurchId int NOT NULL, TypeId tinyint NOT NULL, ScheduleDate date NULL);

        -- the parish and its live mission parishes (the churches of Parish.usp_MassSchedule_Manage 5)
        INSERT INTO @Entries (Id, ChurchId, TypeId, ScheduleDate)
        SELECT s.Id, s.ParishId, s.TypeId, s.ScheduleDate
        FROM dbo.Parish AS c
        INNER JOIN Parish.MassSchedule AS s ON s.ParishId = c.Id AND s.IsDeleted = 0
        WHERE c.IsDeleted = 0 AND (c.Id = @ParishId OR c.MainParishId = @ParishId)
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        INSERT INTO @Rows (Label, Detail, OnDate)
        SELECT TOP (@Take)
               CASE WHEN en.ChurchId <> @ParishId THEN c.Name + N': ' ELSE N'' END + t.Name
                   + ISNULL(N' ' + days.Names, N'') + ISNULL(N' - ' + s.Description, N''),
               times.Lines, en.ScheduleDate
        FROM @Entries AS en
        INNER JOIN Parish.MassSchedule AS s ON s.Id = en.Id
        INNER JOIN dbo.Parish AS c ON c.Id = en.ChurchId
        INNER JOIN Parish.MassType AS t ON t.Id = en.TypeId
        OUTER APPLY (SELECT STRING_AGG(d.Name, N', ') WITHIN GROUP (ORDER BY d.Id) AS Names
                     FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS d ON d.Id = sd.DayId WHERE sd.ScheduleId = s.Id) AS days
        OUTER APPLY (SELECT STRING_AGG(CONVERT(char(5), tm.StartsAt, 108) + N' ' + pl.Name + N' (' + lg.Name + N')' + ISNULL(N' ' + tm.Note, N''), N'; ') WITHIN GROUP (ORDER BY tm.RowNo) AS Lines
                     FROM Parish.MassScheduleTime AS tm
                     INNER JOIN Parish.MassPlace AS pl ON pl.Id = tm.PlaceId
                     INNER JOIN dbo.Language AS lg ON lg.Id = tm.LanguageId
                     WHERE tm.ScheduleId = s.Id) AS times
        ORDER BY CASE WHEN en.ChurchId = @ParishId THEN 0 ELSE 1 END, c.Name, en.TypeId, en.ScheduleDate, en.Id;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetStaffList
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetStaffList
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Withheld int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 7) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;

        -- the prefix of a first or last name; the wildcards of the typed text are escaped
        DECLARE @Text nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
        DECLARE @Starts nvarchar(210) = REPLACE(REPLACE(REPLACE(@Text, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%';
        DECLARE @Staff TABLE (UserId int NOT NULL PRIMARY KEY, Name nvarchar(201) NULL, RoleName nvarchar(50) NULL, IsAdult bit NOT NULL, SortName nvarchar(201) NOT NULL);

        INSERT INTO @Staff (UserId, Name, RoleName, IsAdult, SortName)
        SELECT st.UserId, CASE WHEN a.IsAdult = 1 THEN u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END END,
               CASE WHEN a.IsAdult = 1 THEN r.Name END, a.IsAdult, ISNULL(u.LastName, N'') + N' ' + u.FirstName
        FROM Parish.Staff AS st
        INNER JOIN dbo.UserDetails AS u ON u.Id = st.UserId AND u.IsDeleted = 0
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        CROSS APPLY (SELECT CAST(CASE WHEN st.DateOfBirth > @Day OR st.DateOfBirth < CONVERT(date, '19000101') THEN 0 WHEN DATEADD(YEAR, 18, st.DateOfBirth) <= @Day THEN 1 ELSE 0 END AS bit) AS IsAdult) AS a
        WHERE st.ParishId = @ParishId AND st.IsDeleted = 0 AND st.IsArchived = 0
          AND (@Text IS NULL OR u.FirstName LIKE @Starts OR u.LastName LIKE @Starts)
        OPTION (RECOMPILE);

        SELECT @Total = COUNT(1), @Withheld = ISNULL(SUM(CASE WHEN s.IsAdult = 0 THEN 1 ELSE 0 END), 0) FROM @Staff AS s;

        INSERT INTO @Rows (Label, Detail)
        SELECT TOP (@Take) s.Name, s.RoleName
        FROM @Staff AS s
        WHERE s.IsAdult = 1
        ORDER BY s.SortName, s.UserId;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, @Withheld AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetFamilyStatistics
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetFamilyStatistics
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 73) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;
        DECLARE @YearStart date = DATEFROMPARTS(YEAR(@Day), 1, 1), @NextYear date = DATEADD(YEAR, 1, DATEFROMPARTS(YEAR(@Day), 1, 1)), @Last30 date = DATEADD(DAY, -30, @Day);
        DECLARE @YearStartAt datetime2(3) = CAST(@YearStart AS datetime2(3)), @NextYearAt datetime2(3) = CAST(@NextYear AS datetime2(3));
        DECLARE @Active int, @Inactive int, @NewYear int, @NewLast30 int, @MadeInactive int, @Deleted int, @Transferred int;

        -- one pass over the families of the parish (IX_Family_Statistics): the same rules as the month rows of Parish.usp_Report_FamilyStatistics, added up for the year
        SELECT @Active = ISNULL(SUM(CASE WHEN f.IsDeleted = 0 AND f.IsActive = 1 THEN 1 ELSE 0 END), 0),
               @Inactive = ISNULL(SUM(CASE WHEN f.IsDeleted = 0 AND f.IsActive = 0 THEN 1 ELSE 0 END), 0),
               @NewYear = ISNULL(SUM(CASE WHEN f.RegisteredOn >= @YearStart AND f.RegisteredOn < @NextYear THEN 1 ELSE 0 END), 0),
               @NewLast30 = ISNULL(SUM(CASE WHEN f.RegisteredOn > @Last30 AND f.RegisteredOn <= @Day THEN 1 ELSE 0 END), 0),
               @MadeInactive = ISNULL(SUM(CASE WHEN f.IsActive = 0 AND f.InactiveOn >= @YearStart AND f.InactiveOn < @NextYear THEN 1 ELSE 0 END), 0),
               @Deleted = ISNULL(SUM(CASE WHEN f.IsDeleted = 1 AND f.DeletedAt >= @YearStartAt AND f.DeletedAt < @NextYearAt THEN 1 ELSE 0 END), 0)
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId
        OPTION (RECOMPILE);

        SELECT @Transferred = COUNT(1)
        FROM Parish.FamilyTransfer AS t
        WHERE t.FromParishId = @ParishId AND t.TransferredAt >= @YearStartAt AND t.TransferredAt < @NextYearAt
        OPTION (RECOMPILE);

        INSERT INTO @Rows (Label, Number)
        VALUES (N'Active families', @Active), (N'Inactive families', @Inactive), (N'New families this year', @NewYear), (N'New families in the last 30 days', @NewLast30),
               (N'Families made inactive this year', @MadeInactive), (N'Families transferred out this year', @Transferred), (N'Families deleted this year', @Deleted);
        SET @Total = @@ROWCOUNT;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_ParishGetMemberStatistics
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetMemberStatistics
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 74) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;
        DECLARE @YearStartAt datetime2(3) = CAST(DATEFROMPARTS(YEAR(@Day), 1, 1) AS datetime2(3)), @Last30At datetime2(3) = CAST(DATEADD(DAY, -29, @Day) AS datetime2(3));
        DECLARE @Under18 date = DATEADD(YEAR, -18, @Day), @From65 date = DATEADD(YEAR, -65, @Day);
        DECLARE @All int, @Active int, @Inactive int, @Men int, @Women int, @Children int, @Adults int, @Seniors int, @NewYear int, @NewLast30 int;

        -- one pass over the live, not archived members of the parish; counts only (never a name or a date of birth)
        SELECT @All = COUNT(1),
               @Active = ISNULL(SUM(CASE WHEN m.IsActive = 1 THEN 1 ELSE 0 END), 0),
               @Inactive = ISNULL(SUM(CASE WHEN m.IsActive = 0 THEN 1 ELSE 0 END), 0),
               @Men = ISNULL(SUM(CASE WHEN m.Gender = 0 THEN 1 ELSE 0 END), 0),
               @Women = ISNULL(SUM(CASE WHEN m.Gender = 1 THEN 1 ELSE 0 END), 0),
               @Children = ISNULL(SUM(CASE WHEN m.DateOfBirth > @Under18 AND m.DateOfBirth <= @Day THEN 1 ELSE 0 END), 0),
               @Adults = ISNULL(SUM(CASE WHEN m.DateOfBirth <= @Under18 AND m.DateOfBirth > @From65 THEN 1 ELSE 0 END), 0),
               @Seniors = ISNULL(SUM(CASE WHEN m.DateOfBirth <= @From65 THEN 1 ELSE 0 END), 0),
               @NewYear = ISNULL(SUM(CASE WHEN m.CreatedAt >= @YearStartAt THEN 1 ELSE 0 END), 0),
               @NewLast30 = ISNULL(SUM(CASE WHEN m.CreatedAt >= @Last30At THEN 1 ELSE 0 END), 0)
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
        OPTION (RECOMPILE);

        INSERT INTO @Rows (Label, Number)
        VALUES (N'Members', @All), (N'Active members', @Active), (N'Inactive members', @Inactive), (N'Men', @Men), (N'Women', @Women), (N'Children under 18', @Children),
               (N'Adults 18 to 64', @Adults), (N'Seniors 65 and over', @Seniors), (N'New members this year', @NewYear), (N'New members in the last 30 days', @NewLast30);
        SET @Total = @@ROWCOUNT;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

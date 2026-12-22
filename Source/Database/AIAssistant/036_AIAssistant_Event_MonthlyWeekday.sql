-- AIAssistant script 036: the AI chat says how a monthly event repeats (2026-12-22): "Repeats monthly on the First Friday until ..." for the recurrence 3 of 2.Script/945; before, such an event had no repeat text.
-- What it holds: usp_DataTool_DioceseGetUpcomingEvents (from 022) and usp_DataTool_ParishGetUpcomingEvents (from 023) re-created; only the repeat text of a row changes.
-- Depends on: 022, 023; 2.Script 945_dbo_ChurchEvent_MonthlyWeekday.sql (dbo.fn_ChurchEvent_WeekdayOfMonth). Never re-run 022, 023 or the all-in-one file after it without running it again.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_DioceseGetUpcomingEvents
    @DioceseId int,
    @ParishId  int           = NULL,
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

    IF AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 60) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(@DioceseId, NULL, NULL) AS t;
        SELECT @PeriodStart = p.PeriodStart, @PeriodEnd = p.PeriodEnd FROM AIAssistant.fn_DataTool_Period(@Day, @Period, 'next30') AS p;

        DECLARE @Now datetime2(0) = SYSUTCDATETIME();
        DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, StartDate date NOT NULL, TimeFrom time(0) NULL);

        -- live = Published and inside its publish window (UTC, the rule of dbo.usp_ChurchEvent_Manage); a role match = no audience role, or one the user holds; a manager would also see drafts, the assistant never does
        INSERT INTO @Visible (Id, StartDate, TimeFrom)
        SELECT e.Id, e.StartDate, e.TimeFrom
        FROM dbo.ChurchEvent AS e
        WHERE e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0 AND e.Status = 2
          AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
          AND e.LastDate >= @PeriodStart AND e.StartDate <= @PeriodEnd
          AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
               OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        INSERT INTO @Rows (Label, Detail, OnDate, EndDate, Number)
        SELECT TOP (@Take) e.Title,
               CONCAT_WS(N'; ',
                         CASE WHEN e.IsAllDay = 1 THEN N'All day' WHEN e.TimeFrom IS NOT NULL THEN N'Time ' + CONVERT(char(5), e.TimeFrom, 108) + ISNULL(N' to ' + CONVERT(char(5), e.TimeTo, 108), N'') END,
                         e.VenueName,
                         CASE e.Recurrence WHEN 1 THEN N'Repeats weekly until ' + CONVERT(char(10), e.RecurrenceUntil, 23) WHEN 2 THEN N'Repeats monthly until ' + CONVERT(char(10), e.RecurrenceUntil, 23)
                                           WHEN 3 THEN N'Repeats monthly on the ' + (SELECT w.RuleText FROM dbo.fn_ChurchEvent_WeekdayOfMonth(e.StartDate, 0) AS w) + N' until ' + CONVERT(char(10), e.RecurrenceUntil, 23) END,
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
                         CASE e.Recurrence WHEN 1 THEN N'Repeats weekly until ' + CONVERT(char(10), e.RecurrenceUntil, 23) WHEN 2 THEN N'Repeats monthly until ' + CONVERT(char(10), e.RecurrenceUntil, 23)
                                           WHEN 3 THEN N'Repeats monthly on the ' + (SELECT w.RuleText FROM dbo.fn_ChurchEvent_WeekdayOfMonth(e.StartDate, 0) AS w) + N' until ' + CONVERT(char(10), e.RecurrenceUntil, 23) END,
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

-- Events: the recurrence 3, monthly on the same weekday as StartDate ("every first Friday"), for the Diocese and Parish portals.
-- Why: 2 (monthly) repeats on the day of the month, so an event of Friday 4 December came back on Monday 4 January; "the first Friday of every month" could not be entered.
-- dbo.ChurchEvent.Recurrence: 0 none, 1 weekly, 2 monthly on the day of the month of StartDate, 3 monthly on the weekday of StartDate: the 1st to 4th of its month (days 1 to 28), or the LAST
--   one when StartDate is the 5th of its month (days 29 to 31), because most months have no 5th. CK_ChurchEvent_Recurrence allows 0 to 3. No row changes; 0, 1 and 2 behave as before.
-- dbo.fn_ChurchEvent_WeekdayOfMonth(@StartDate, @Months): the date of that weekday in the month @Months after the month of @StartDate (0 = @StartDate itself) and RuleText ("First Friday").
-- dbo.fn_ChurchEvent_Recurrence(@Recurrence, @StartDate): the name the grids show (None, Weekly, Monthly On Day 4, Monthly On The First Friday). Both are inline and independent of the
--   language and DATEFIRST of the session. The frontend holds the same rule in events/utils/eventRecurrence.ts.
-- dbo.usp_ChurchEvent_Manage version 3, from 551: ActionId 11 (calendar) generates the occurrences of 3, ActionId 5 (list) searches the new names. Everything else is as in 551.
-- Deploy with the Diocese and Parish APIs and portals of the same change. Never re-run 161 or 551 after it.
-- Depends on: 161_dbo_ChurchEvent.sql, 551_dbo_ChurchEvent_SearchAllColumns.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ChurchEvent_Recurrence' AND parent_object_id = OBJECT_ID(N'dbo.ChurchEvent') AND definition LIKE N'%(3)%')
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.CK_ChurchEvent_Recurrence', N'C') IS NOT NULL
        ALTER TABLE dbo.ChurchEvent DROP CONSTRAINT CK_ChurchEvent_Recurrence;
    ALTER TABLE dbo.ChurchEvent WITH CHECK ADD CONSTRAINT CK_ChurchEvent_Recurrence CHECK (Recurrence BETWEEN 0 AND 3);
    COMMIT TRANSACTION;
END
GO

-- 1 January 1900 was a Monday, so the days since then modulo 7 are the weekday (0 Monday to 6 Sunday).
CREATE OR ALTER FUNCTION dbo.fn_ChurchEvent_WeekdayOfMonth (@StartDate date, @Months int)
RETURNS TABLE
AS
RETURN
(
    SELECT CASE WHEN s.Nth = 5 THEN DATEADD(DAY, -((DATEDIFF(DAY, s.Monday, m.LastDay) % 7 - s.Weekday + 7) % 7), m.LastDay)
                ELSE DATEADD(DAY, (s.Weekday - DATEDIFF(DAY, s.Monday, m.FirstDay) % 7 + 7) % 7 + 7 * (s.Nth - 1), m.FirstDay) END AS OccurrenceDate,
           CHOOSE(s.Nth, N'First', N'Second', N'Third', N'Fourth', N'Last') + N' '
               + CHOOSE(s.Weekday + 1, N'Monday', N'Tuesday', N'Wednesday', N'Thursday', N'Friday', N'Saturday', N'Sunday') AS RuleText
    FROM (SELECT CONVERT(date, '19000101') AS Monday, DATEDIFF(DAY, CONVERT(date, '19000101'), @StartDate) % 7 AS Weekday, (DAY(@StartDate) - 1) / 7 + 1 AS Nth) AS s
    CROSS APPLY (SELECT DATEADD(MONTH, DATEDIFF(MONTH, s.Monday, @StartDate) + @Months, s.Monday) AS FirstDay, EOMONTH(@StartDate, @Months) AS LastDay) AS m
);
GO

CREATE OR ALTER FUNCTION dbo.fn_ChurchEvent_Recurrence (@Recurrence tinyint, @StartDate date)
RETURNS TABLE
AS
RETURN
(
    SELECT CASE @Recurrence WHEN 0 THEN N'None' WHEN 1 THEN N'Weekly' WHEN 2 THEN N'Monthly On Day ' + CONVERT(nvarchar(2), DAY(@StartDate)) WHEN 3 THEN N'Monthly On The ' + w.RuleText END AS RecurrenceName
    FROM dbo.fn_ChurchEvent_WeekdayOfMonth(@StartDate, 0) AS w
);
GO

CREATE OR ALTER PROCEDURE dbo.usp_ChurchEvent_Manage
    @ActionId               int,
    @DioceseId              int,
    @ParishId               int                = NULL,
    @CallerId               int,
    @CanManage              bit                = 0,
    @Id                     int                = NULL,
    @CategoryId             int                = NULL,
    @Title                  nvarchar(200)      = NULL,
    @StartDate              date               = NULL,
    @EndDate                date               = NULL,
    @IsAllDay               bit                = NULL,
    @TimeFrom               time(0)            = NULL,
    @TimeTo                 time(0)            = NULL,
    @ScheduleNote           nvarchar(200)      = NULL,
    @VenueName              nvarchar(200)      = NULL,
    @Address                nvarchar(500)      = NULL,
    @MapUrl                 nvarchar(500)      = NULL,
    @OnlineMeetingUrl       nvarchar(500)      = NULL,
    @Recurrence             tinyint            = NULL,
    @RecurrenceUntil        date               = NULL,
    @ShortDescription       nvarchar(500)      = NULL,
    @Description            nvarchar(max)      = NULL,
    @IsRegistrationRequired bit                = NULL,
    @RegistrationUrl        nvarchar(500)      = NULL,
    @RegistrationDeadline   date               = NULL,
    @CostInfo               nvarchar(500)      = NULL,
    @ContactName            nvarchar(150)      = NULL,
    @ContactEmail           nvarchar(256)      = NULL,
    @ContactPhone           nvarchar(30)       = NULL,
    @Status                 tinyint            = NULL,
    @PublishAt              datetime2(0)       = NULL,
    @ExpiresAt              datetime2(0)       = NULL,
    @IsFeatured             bit                = NULL,
    @AllParishes            bit                = NULL,
    @ParishIds              dbo.NewsIdListType READONLY,
    @RoleIds                dbo.NewsIdListType READONLY,
    @EventId                int                = NULL,
    @FileId                 int                = NULL,
    @Kind                   tinyint            = NULL,
    @OriginalName           nvarchar(255)      = NULL,
    @StoredName             nvarchar(100)      = NULL,
    @ContentType            nvarchar(100)      = NULL,
    @SizeBytes              int                = NULL,
    @Source                 tinyint            = NULL,
    @When                   tinyint            = NULL,
    @FromDate               date               = NULL,
    @ToDate                 date               = NULL,
    @PageNumber             int                = 1,
    @PageSize               int                = 10,
    @Search                 nvarchar(100)      = NULL,
    @SortBy                 nvarchar(50)       = NULL,
    @SortDescending         bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @ImageKind tinyint = 1, @FlyerKind tinyint = 2;
    DECLARE @MaxImages int = 20, @MaxCalendarDays int = 62, @MaxEventDays int = 31;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;

    -- The roles the portal offers (actions 1, 2 and 6).
    DECLARE @OfferedRoles TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @OfferedRoles (Id, Name)
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = @GlobalRoleType AND r.DioceseId IS NULL AND r.ParishId IS NULL)
               OR (@IsDiocesePortal = 0 AND r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

    -- Options (6).
    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Name, c.IsSystem
        FROM dbo.ChurchEventCategory AS c
        WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId)
        ORDER BY c.Name, c.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5, 9 and 11).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9, 11)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- Get by id (4) and file info (9): the one event, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0, @VisibleCategoryId int = NULL;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @EventId END;

        SELECT @VisibleId = e.Id, @VisibleCategoryId = e.CategoryId,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR e.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.ChurchEvent AS e
        WHERE e.Id = @Target AND e.DioceseId = @DioceseId AND e.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL
                AND (@CanManage = 1 OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND e.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id)))))
               OR (@IsDiocesePortal = 0 AND e.ParishId IS NULL
                   AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                   AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS ep WHERE ep.ChurchEventId = e.Id AND ep.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                        OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))));

        IF @ActionId = 9
        BEGIN
            IF @FileId IS NULL
                SELECT e.BannerStoredName AS StoredName, e.BannerOriginalName AS OriginalName,
                       CASE WHEN e.BannerStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.ChurchEvent AS e
                WHERE e.Id = @VisibleId AND e.BannerStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.ChurchEventFile AS f
                WHERE f.Id = @FileId AND f.ChurchEventId = @VisibleId;
            RETURN;
        END

        SELECT e.Id, e.ParishId, e.CategoryId, c.Name AS CategoryName, e.Title, CONVERT(char(10), e.StartDate, 23) AS StartDate, CONVERT(char(10), e.EndDate, 23) AS EndDate,
               e.IsAllDay, CONVERT(char(5), e.TimeFrom, 108) AS TimeFrom, CONVERT(char(5), e.TimeTo, 108) AS TimeTo, e.ScheduleNote, e.VenueName, e.Address, e.MapUrl,
               e.OnlineMeetingUrl, e.Recurrence, CONVERT(char(10), e.RecurrenceUntil, 23) AS RecurrenceUntil, e.ShortDescription, e.Description, e.IsRegistrationRequired,
               e.RegistrationUrl, CONVERT(char(10), e.RegistrationDeadline, 23) AS RegistrationDeadline, e.CostInfo, e.ContactName, e.ContactEmail, e.ContactPhone,
               e.BannerOriginalName, e.Status, CONVERT(nvarchar(19), e.PublishAt, 126) + N'Z' AS PublishAt, CONVERT(nvarchar(19), e.ExpiresAt, 126) + N'Z' AS ExpiresAt,
               e.IsFeatured, e.AllParishes, CAST(CASE WHEN e.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese, @Editable AS IsEditable,
               CAST(CASE WHEN e.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM dbo.ChurchEvent AS e
        INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = e.CategoryId
        WHERE e.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.ChurchEventParish AS ep
        INNER JOIN dbo.Parish AS p ON p.Id = ep.ParishId
        WHERE ep.ChurchEventId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.ChurchEventRole AS er
        INNER JOIN dbo.Role AS r ON r.Id = er.RoleId
        WHERE er.ChurchEventId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes, f.SortOrder
        FROM dbo.ChurchEventFile AS f
        WHERE f.ChurchEventId = @VisibleId
        ORDER BY f.Kind, f.SortOrder, f.Id;

        -- Related: other visible, live, upcoming events of the same category (each branch a seek on IX_ChurchEvent_CategoryId).
        WITH Related AS
        (
            SELECT e.Id, e.Title, e.StartDate, e.EndDate
            FROM dbo.ChurchEvent AS e
            WHERE @VisibleId IS NOT NULL AND e.CategoryId = @VisibleCategoryId AND e.DioceseId = @DioceseId AND e.LastDate >= @Today AND e.IsDeleted = 0
              AND e.Id <> @VisibleId AND @IsDiocesePortal = 1 AND e.ParishId IS NULL
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate
            FROM dbo.ChurchEvent AS e
            WHERE @VisibleId IS NOT NULL AND e.CategoryId = @VisibleCategoryId AND e.DioceseId = @DioceseId AND e.LastDate >= @Today AND e.IsDeleted = 0
              AND e.Id <> @VisibleId AND @IsDiocesePortal = 0 AND e.ParishId = @ParishId
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (@CanManage = 1
                   OR NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate
            FROM dbo.ChurchEvent AS e
            WHERE @VisibleId IS NOT NULL AND e.CategoryId = @VisibleCategoryId AND e.DioceseId = @DioceseId AND e.LastDate >= @Today AND e.IsDeleted = 0
              AND e.Id <> @VisibleId AND @IsDiocesePortal = 0 AND e.ParishId IS NULL
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS ep WHERE ep.ChurchEventId = e.Id AND ep.ParishId = @ParishId))
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        )
        SELECT TOP (5) r.Id, r.Title, CONVERT(char(10), r.StartDate, 23) AS StartDate, CONVERT(char(10), r.EndDate, 23) AS EndDate
        FROM Related AS r
        ORDER BY r.StartDate, r.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(302) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'startDate') THEN @SortBy ELSE N'startDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'startDate') THEN @SortDescending WHEN @When = 1 THEN 0 ELSE 1 END;

        WITH Visible AS
        (
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 1 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0
              AND (@CanManage = 1 OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND e.DioceseId = @DioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0
              AND (@CanManage = 1
                   OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                            OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 1 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEventParish AS ep
            INNER JOIN dbo.ChurchEvent AS e ON e.Id = ep.ChurchEventId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND ep.ParishId = @ParishId
              AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 0 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.ChurchEventCategory AS sc WHERE sc.Id = v.CategoryId AND sc.Name LIKE @Pattern)
               OR CONVERT(varchar(10), v.StartDate, 101) LIKE @Pattern
               OR CONVERT(varchar(10), v.EndDate, 101) LIKE @Pattern
               OR CASE WHEN v.IsAllDay = 1 THEN N'All Day' END LIKE @Pattern
               OR (v.IsAllDay = 0 AND CASE WHEN v.TimeFrom IS NOT NULL AND v.TimeTo IS NOT NULL THEN CONVERT(char(5), v.TimeFrom, 108) + N' - ' + CONVERT(char(5), v.TimeTo, 108) WHEN v.TimeFrom IS NOT NULL THEN CONVERT(char(5), v.TimeFrom, 108) WHEN v.TimeTo IS NOT NULL THEN N'Until ' + CONVERT(char(5), v.TimeTo, 108) END LIKE @Pattern)
               OR EXISTS (SELECT 1 FROM dbo.fn_ChurchEvent_Recurrence(v.Recurrence, v.StartDate) AS rn WHERE rn.RecurrenceName LIKE @Pattern)
               OR v.VenueName LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CONVERT(varchar(10), v.PublishAt, 101) LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (ISNULL(@When, 0) = 0 OR (@When = 1 AND v.LastDate >= @Today) OR (@When = 2 AND v.LastDate < @Today))
        ORDER BY CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortKey = N'startDate' AND @Descending = 0 THEN v.StartDate END ASC,
                 CASE WHEN @SortKey = N'startDate' AND @Descending = 1 THEN v.StartDate END DESC,
                 CASE WHEN @Descending = 0 THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.Id, e.Title, c.Name AS CategoryName, CONVERT(char(10), e.StartDate, 23) AS StartDate, CONVERT(char(10), e.EndDate, 23) AS EndDate, e.IsAllDay,
               CONVERT(char(5), e.TimeFrom, 108) AS TimeFrom, CONVERT(char(5), e.TimeTo, 108) AS TimeTo, e.Recurrence, e.VenueName, e.Status,
               CONVERT(nvarchar(19), e.PublishAt, 126) + N'Z' AS PublishAt, e.IsFeatured,
               CAST(CASE WHEN e.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR e.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable,
               CAST(CASE WHEN e.BannerStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasBanner
        FROM @Page AS pg
        INNER JOIN dbo.ChurchEvent AS e ON e.Id = pg.Id
        INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = e.CategoryId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 1 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0
              AND (@CanManage = 1 OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND e.DioceseId = @DioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0
              AND (@CanManage = 1
                   OR (e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                            OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 1 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
            UNION ALL
            SELECT e.Id, e.Title, e.StartDate, e.EndDate, e.IsAllDay, e.TimeFrom, e.TimeTo, e.Recurrence, e.VenueName, e.PublishAt, e.Status, e.CategoryId, e.IsFeatured, e.LastDate
            FROM dbo.ChurchEventParish AS ep
            INNER JOIN dbo.ChurchEvent AS e ON e.Id = ep.ChurchEventId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND ep.ParishId = @ParishId
              AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.AllParishes = 0 AND e.IsDeleted = 0
              AND e.Status = @Published AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.ChurchEventCategory AS sc WHERE sc.Id = v.CategoryId AND sc.Name LIKE @Pattern)
               OR CONVERT(varchar(10), v.StartDate, 101) LIKE @Pattern
               OR CONVERT(varchar(10), v.EndDate, 101) LIKE @Pattern
               OR CASE WHEN v.IsAllDay = 1 THEN N'All Day' END LIKE @Pattern
               OR (v.IsAllDay = 0 AND CASE WHEN v.TimeFrom IS NOT NULL AND v.TimeTo IS NOT NULL THEN CONVERT(char(5), v.TimeFrom, 108) + N' - ' + CONVERT(char(5), v.TimeTo, 108) WHEN v.TimeFrom IS NOT NULL THEN CONVERT(char(5), v.TimeFrom, 108) WHEN v.TimeTo IS NOT NULL THEN N'Until ' + CONVERT(char(5), v.TimeTo, 108) END LIKE @Pattern)
               OR EXISTS (SELECT 1 FROM dbo.fn_ChurchEvent_Recurrence(v.Recurrence, v.StartDate) AS rn WHERE rn.RecurrenceName LIKE @Pattern)
               OR v.VenueName LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CONVERT(varchar(10), v.PublishAt, 101) LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@CategoryId IS NULL OR v.CategoryId = @CategoryId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (ISNULL(@When, 0) = 0 OR (@When = 1 AND v.LastDate >= @Today) OR (@When = 2 AND v.LastDate < @Today))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- Calendar (11): the published events that can reach the range (LastDate seek on IX_ChurchEvent_Calendar, StartDate <= @ToDate), then their occurrences generated
    -- set-based from a number list, kept when they overlap the range.
    IF @ActionId = 11
    BEGIN
        IF @FromDate IS NULL OR @ToDate IS NULL OR @ToDate < @FromDate OR DATEDIFF(DAY, @FromDate, @ToDate) > @MaxCalendarDays
            THROW 50003, 'The calendar range must be 0 to 62 days.', 1;

        DECLARE @ReachFrom date = DATEADD(DAY, -@MaxEventDays, @FromDate);

        WITH Candidate AS
        (
            SELECT e.Id, e.ParishId, e.CategoryId, e.StartDate, e.EndDate, e.Recurrence, e.RecurrenceUntil
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 1 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0 AND e.Status = 2
              AND e.LastDate >= @ReachFrom AND e.StartDate <= @ToDate
              AND (@CanManage = 1 OR (e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)))
            UNION ALL
            SELECT e.Id, e.ParishId, e.CategoryId, e.StartDate, e.EndDate, e.Recurrence, e.RecurrenceUntil
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND e.DioceseId = @DioceseId AND e.ParishId = @ParishId AND e.IsDeleted = 0 AND e.Status = 2
              AND e.LastDate >= @ReachFrom AND e.StartDate <= @ToDate
              AND (@CanManage = 1
                   OR (e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                            OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))))
            UNION ALL
            SELECT e.Id, e.ParishId, e.CategoryId, e.StartDate, e.EndDate, e.Recurrence, e.RecurrenceUntil
            FROM dbo.ChurchEvent AS e
            WHERE @IsDiocesePortal = 0 AND e.DioceseId = @DioceseId AND e.ParishId IS NULL AND e.IsDeleted = 0 AND e.Status = 2
              AND e.LastDate >= @ReachFrom AND e.StartDate <= @ToDate
              AND e.PublishAt <= @Now AND (e.ExpiresAt IS NULL OR e.ExpiresAt > @Now)
              AND (e.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.ChurchEventParish AS ep WHERE ep.ChurchEventId = e.Id AND ep.ParishId = @ParishId))
              AND (NOT EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er WHERE er.ChurchEventId = e.Id)
                   OR EXISTS (SELECT 1 FROM dbo.ChurchEventRole AS er INNER JOIN @Held AS h ON h.RoleId = er.RoleId WHERE er.ChurchEventId = e.Id))
        ),
        Ranged AS
        (
            -- The first and last repetition k that can overlap the range: weekly from ceiling((days to @FromDate - length) / 7), monthly from two months before @FromDate
            -- (an event lasts at most 31 days); a one-off event only k = 0.
            SELECT c.Id, c.ParishId, c.CategoryId, c.StartDate, c.Recurrence, c.RecurrenceUntil, x.Length,
                   CASE WHEN c.Recurrence = 1 AND DATEDIFF(DAY, c.StartDate, @FromDate) - x.Length > 0 THEN (DATEDIFF(DAY, c.StartDate, @FromDate) - x.Length + 6) / 7
                        WHEN c.Recurrence IN (2, 3) AND DATEDIFF(MONTH, c.StartDate, @FromDate) > 2 THEN DATEDIFF(MONTH, c.StartDate, @FromDate) - 2
                        ELSE 0 END AS FirstK,
                   CASE WHEN c.Recurrence = 1 THEN DATEDIFF(DAY, c.StartDate, @ToDate) / 7
                        WHEN c.Recurrence IN (2, 3) THEN DATEDIFF(MONTH, c.StartDate, @ToDate)
                        ELSE 0 END AS LastK
            FROM Candidate AS c
            CROSS APPLY (SELECT DATEDIFF(DAY, c.StartDate, c.EndDate) AS Length) AS x
        ),
        Occurrence AS
        (
            SELECT r.Id, r.ParishId, r.CategoryId, r.StartDate, r.Recurrence, r.RecurrenceUntil, r.Length,
                   CASE r.Recurrence WHEN 1 THEN DATEADD(DAY, 7 * (r.FirstK + t.N), r.StartDate) WHEN 2 THEN DATEADD(MONTH, r.FirstK + t.N, r.StartDate) WHEN 3 THEN w.OccurrenceDate ELSE r.StartDate END AS OccurrenceStart
            FROM Ranged AS r
            INNER JOIN (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9), (10), (11), (12), (13), (14), (15), (16), (17), (18), (19)) AS t (N) ON t.N <= r.LastK - r.FirstK
            CROSS APPLY dbo.fn_ChurchEvent_WeekdayOfMonth(r.StartDate, r.FirstK + t.N) AS w
        )
        SELECT o.Id AS EventId, e.Title, o.CategoryId, c.Name AS CategoryName, CONVERT(char(10), o.OccurrenceStart, 23) AS OccurrenceStart,
               CONVERT(char(10), DATEADD(DAY, o.Length, o.OccurrenceStart), 23) AS OccurrenceEnd, e.IsAllDay, CONVERT(char(5), e.TimeFrom, 108) AS TimeFrom,
               CONVERT(char(5), e.TimeTo, 108) AS TimeTo, CAST(CASE WHEN o.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese
        FROM Occurrence AS o
        INNER JOIN dbo.ChurchEvent AS e ON e.Id = o.Id
        INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = o.CategoryId
        WHERE o.OccurrenceStart <= @ToDate AND DATEADD(DAY, o.Length, o.OccurrenceStart) >= @FromDate
          AND (o.Recurrence = 0 OR o.OccurrenceStart <= o.RecurrenceUntil)
          AND (o.Recurrence <> 2 OR DAY(o.OccurrenceStart) = DAY(o.StartDate))
          AND (@CategoryId IS NULL OR o.CategoryId = @CategoryId)
        ORDER BY o.OccurrenceStart, e.TimeFrom, e.Title, o.Id
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing event (2, 3, 7, 8, 10): the event must be a live event of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3) THEN @Id ELSE @EventId END;
    IF @ActionId IN (2, 3, 7, 8, 10)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.ChurchEvent AS e
                           WHERE e.Id = @Item AND e.DioceseId = @DioceseId AND e.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND e.ParishId IS NULL) OR e.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId IN (7, 10)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.ChurchEvent SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @ReplacedFlyer TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The event row is locked so two uploads at once cannot both pass the count or both keep a flyer.
            UPDATE dbo.ChurchEvent SET UpdatedAt = UpdatedAt WHERE Id = @EventId;

            IF @Kind = @ImageKind AND (SELECT COUNT(1) FROM dbo.ChurchEventFile WHERE ChurchEventId = @EventId AND Kind = @ImageKind) >= @MaxImages
            BEGIN
                COMMIT TRANSACTION;   -- nothing was changed; a COMMIT (not a ROLLBACK) keeps the procedure usable inside a caller's transaction
                SELECT -8 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
                RETURN;
            END

            IF @Kind = @FlyerKind
                DELETE FROM dbo.ChurchEventFile OUTPUT deleted.StoredName INTO @ReplacedFlyer (StoredName) WHERE ChurchEventId = @EventId AND Kind = @FlyerKind;

            INSERT INTO dbo.ChurchEventFile (ChurchEventId, Kind, OriginalName, StoredName, ContentType, SizeBytes, SortOrder, CreatedBy)
            SELECT @EventId, @Kind, @OriginalName, @StoredName, @ContentType, @SizeBytes, ISNULL(MAX(f.SortOrder), 0) + 1, @CallerId
            FROM dbo.ChurchEventFile AS f
            WHERE f.ChurchEventId = @EventId AND f.Kind = @Kind;
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result, (SELECT TOP (1) StoredName FROM @ReplacedFlyer) AS PreviousStoredName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.ChurchEventFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE Id = @FileId AND ChurchEventId = @EventId;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.ChurchEvent WHERE Id = @EventId AND BannerStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.ChurchEvent
        SET BannerOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, BannerStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.BannerStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @EventId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.ChurchEventCategory AS c WHERE c.Id = @CategoryId AND c.IsDeleted = 0 AND (c.DioceseId IS NULL OR c.DioceseId = @DioceseId))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @RoleIds AS x WHERE NOT EXISTS (SELECT 1 FROM @OfferedRoles AS o WHERE o.Id = x.Id))
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    DECLARE @StoreAllParishes bit = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@AllParishes, 0) ELSE 0 END;
    IF @IsDiocesePortal = 1
       AND ((@StoreAllParishes = 0 AND NOT EXISTS (SELECT 1 FROM @ParishIds))
            OR EXISTS (SELECT 1 FROM @ParishIds AS x
                       WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = x.Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)))
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    -- The values a choice switches off are stored NULL (the form may still carry them).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @IsAllDay = ISNULL(@IsAllDay, 0);
    SET @Recurrence = ISNULL(@Recurrence, 0);
    SET @IsRegistrationRequired = ISNULL(@IsRegistrationRequired, 0);
    IF @IsAllDay = 1
        SELECT @TimeFrom = NULL, @TimeTo = NULL;
    IF @Recurrence = 0
        SET @RecurrenceUntil = NULL;
    IF @IsRegistrationRequired = 0
        SELECT @RegistrationUrl = NULL, @RegistrationDeadline = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.ChurchEvent (DioceseId, ParishId, CategoryId, Title, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, ScheduleNote, VenueName, Address, MapUrl,
                                         OnlineMeetingUrl, Recurrence, RecurrenceUntil, ShortDescription, Description, IsRegistrationRequired, RegistrationUrl, RegistrationDeadline,
                                         CostInfo, ContactName, ContactEmail, ContactPhone, Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @CategoryId, @Title, @StartDate, @EndDate, @IsAllDay, @TimeFrom, @TimeTo, @ScheduleNote, @VenueName, @Address, @MapUrl,
                    @OnlineMeetingUrl, @Recurrence, @RecurrenceUntil, @ShortDescription, @Description, @IsRegistrationRequired, @RegistrationUrl, @RegistrationDeadline,
                    @CostInfo, @ContactName, @ContactEmail, @ContactPhone, @Status, @PublishAt, @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.ChurchEvent
            SET CategoryId = @CategoryId, Title = @Title, StartDate = @StartDate, EndDate = @EndDate, IsAllDay = @IsAllDay, TimeFrom = @TimeFrom, TimeTo = @TimeTo,
                ScheduleNote = @ScheduleNote, VenueName = @VenueName, Address = @Address, MapUrl = @MapUrl, OnlineMeetingUrl = @OnlineMeetingUrl, Recurrence = @Recurrence,
                RecurrenceUntil = @RecurrenceUntil, ShortDescription = @ShortDescription, Description = @Description, IsRegistrationRequired = @IsRegistrationRequired,
                RegistrationUrl = @RegistrationUrl, RegistrationDeadline = @RegistrationDeadline, CostInfo = @CostInfo, ContactName = @ContactName, ContactEmail = @ContactEmail,
                ContactPhone = @ContactPhone, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0), AllParishes = @StoreAllParishes,
                UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.ChurchEventParish WHERE ChurchEventId = @Id;
            DELETE FROM dbo.ChurchEventRole WHERE ChurchEventId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.ChurchEventParish (ChurchEventId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.ChurchEventRole (ChurchEventId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

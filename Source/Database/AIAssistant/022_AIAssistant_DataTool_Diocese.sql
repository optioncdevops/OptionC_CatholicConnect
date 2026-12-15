-- AIAssistant script 022: the six Diocese portal data tools (read only, one procedure each).
-- Depends on: 021, 010.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_DataTool_DioceseGetBishopMessage
-- ======================================================================================================================================================

-- AI data answers, phase 3: the DIOCESE portal tools (read only; the shared rules, the result shape and the audit are in script 075). One procedure per tool, all with the same parameters
--   @DioceseId, @ParishId (ignored here), @UserId, @RoleId   from the signed-in user's token, never from the model
--   @Period (today, week, month, next30; NULL = the default of the tool), @Limit (rows wanted: below 1 or NULL = 20, above 50 = 50), @Search (a short text, only FindParish), @Today (tests only)
-- and the same two result sets (header: Outcome 1 Ok / 2 Denied, TotalCount, WithheldCount, PeriodStart, PeriodEnd, TimeZoneId; rows: Label, Detail, OnDate, EndDate, Number). Outcome 2 = the user's role has no Read
-- right on the page that shows the same data (fn_DataTool_Right, the Diocese.ModuleRight of the role, fail closed); no data is read then.
--   usp_DataTool_DioceseGetBishopMessage      the current Bishop's message of the diocese (Detail = the stored rich text; the service turns it into plain text). Right: Dashboard (1) or Bishop's Message (6), the two pages that
--                                      show it. Row: Label "Bishop message", OnDate = the UTC date of the last change.
--   usp_DataTool_DioceseGetDioceseOverview    the counts of the Dashboard cards of Diocese.usp_Dashboard_Get (script 421: parishes, mission parishes, vicariates, pastors, staff, religious men and women, seminarians, institutes,
--                                      ministries, programs, and the families and members counted across the diocese's parishes, as the Dashboard does; the "religious away now" figure is not given). Right: Dashboard (1).
--                                      Rows: Label = the card, Number = the count. TotalCount = the number of cards.
--   usp_DataTool_DioceseGetRecentAnnouncements the current diocese announcements the user may see (started, not ended; the Dashboard rule): the Admin and Bishop roles see all, any other role the ones it wrote, those for All and
--                                      those for a role it holds (the audience "Diocese Ministries Head" is not given: fewer rows than the page, never more). Right: Announcements (5). Rows: Label = title, Detail = the text
--                                      (first 2000 characters), OnDate = first day, EndDate = last day. Newest first.
--   usp_DataTool_DioceseGetBirthdays          the birthdays of the clergy (Bishop, pastors, associate and assistant pastors), the diocese staff and the religious men, women and seminarians in a period (default month; month and day
--                                      only, never the year or the age). TotalCount = everyone with a birthday in the period, WithheldCount = those not named (under 18 or an implausible date of birth), the rows name ADULTS
--                                      only (Label = name, Detail = role, OnDate = the day in the period). Right: any of Pastors (14), Religious Men (15), Religious Women (16), Staff (17), Seminarians (43), as the Dashboard.
--   usp_DataTool_DioceseFindParish            parishes (and, with the Mission Parishes right, mission parishes) of the diocese whose name or a word of it starts with @Search (2 to 100 characters): Label = name, Detail = city and
--                                      state, the pastor's name and the parish office phone. Right: Parish (10) for parishes, Mission Parish (11) for missions. TotalCount = all matches, at most @Limit rows.
--   usp_DataTool_DioceseGetUpcomingEvents     the live (Published, inside its publish window) diocese events whose dates touch the period (default next30) and whose audience roles include a role the user holds: Label = title,
--                                      Detail = time, venue and short text, OnDate/EndDate, Number = the recurrence (0 none, 1 weekly, 2 monthly; a repeating event is given once, with its first day). Right: Events (60).
-- Depends on 075 and on dbo.Diocese, dbo.Parish, dbo.State, dbo.UserDetails, dbo.UserRole, dbo.Role, dbo.Vicariate, Diocese.BishopMessage, Diocese.Person, Diocese.Staff, dbo.ReligiousPerson, Diocese.Institute, Diocese.Ministry,
-- Diocese.Program, dbo.Announcement, dbo.AnnouncementAudience, dbo.ChurchEvent, dbo.ChurchEventRole, and (guarded) Parish.Family, Parish.Member, dbo.CongregationPresence. Safe to run more than once.
-- Plan: every list is bounded by the diocese id (IX_Person_BirthMonthDay, IX_ReligiousPerson_BirthMonthDay, IX_Announcement_Diocese_List, IX_ChurchEvent_Calendar, IX_Parish_List); see Source/Tests/Database/AIAssistant/phase-8-data-tools.
-- Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_DioceseGetBishopMessage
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

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 1) NOT IN (1, 2) AND AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 6) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        INSERT INTO @Rows (Label, Detail, OnDate)
        SELECT N'Bishop message', b.Message, CAST(COALESCE(b.UpdatedAt, b.CreatedAt) AS date)
        FROM Diocese.BishopMessage AS b
        WHERE b.DioceseId = @DioceseId;
        SET @Total = @@ROWCOUNT;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_DioceseGetDioceseOverview
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_DioceseGetDioceseOverview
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

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 1) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @ReligiousMenRoleId int = 8, @ReligiousWomenRoleId int = 9, @SeminarianRoleId int = 35;
        DECLARE @Families int = NULL, @Members int = NULL, @Congregations int = NULL;

        -- the tables of the other portals are read only when they exist (as the Dashboard does): a diocese without the Parish portal shows no family and member count
        IF OBJECT_ID(N'Parish.Family', N'U') IS NOT NULL
            SELECT @Families = COUNT(1)
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Family AS f ON f.ParishId = pa.Id AND f.IsDeleted = 0 AND f.IsActive = 1
            WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0;

        IF OBJECT_ID(N'Parish.Member', N'U') IS NOT NULL
            SELECT @Members = COUNT(1)
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Member AS m ON m.ParishId = pa.Id AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1
            WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0;

        IF OBJECT_ID(N'dbo.CongregationPresence', N'U') IS NOT NULL
            SELECT @Congregations = COUNT(1) FROM dbo.CongregationPresence AS cp WHERE cp.DioceseId = @DioceseId AND cp.Status = 1 AND cp.IsDeleted = 0;

        INSERT INTO @Rows (Label, Number)
        SELECT v.Label, v.Number
        FROM (VALUES
              (1, N'Parishes', (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)),
              (2, N'Mission parishes', (SELECT COUNT(1) FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NOT NULL AND p.IsDeleted = 0)),
              (3, N'Vicariates', (SELECT COUNT(1) FROM dbo.Vicariate AS vi WHERE vi.DioceseId = @DioceseId AND vi.IsDeleted = 0)),
              (4, N'Pastors', (SELECT COUNT(1) FROM dbo.UserDetails AS u WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId))),
              (5, N'Staff', (SELECT COUNT(1) FROM Diocese.Staff AS s WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0)),
              (6, N'Religious men', (SELECT COUNT(1) FROM dbo.ReligiousPerson AS r WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.RoleId = @ReligiousMenRoleId)),
              (7, N'Religious women', (SELECT COUNT(1) FROM dbo.ReligiousPerson AS r WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.RoleId = @ReligiousWomenRoleId)),
              (8, N'Seminarians', (SELECT COUNT(1) FROM dbo.ReligiousPerson AS r WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND r.RoleId = @SeminarianRoleId)),
              (9, N'Institutes', (SELECT COUNT(1) FROM Diocese.Institute AS i WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0)),
              (10, N'Ministry bodies', (SELECT COUNT(1) FROM Diocese.Ministry AS m WHERE m.DioceseId = @DioceseId AND m.IsDeleted = 0 AND m.IsActive = 1)),
              (11, N'Programs', (SELECT COUNT(1) FROM Diocese.Program AS g WHERE g.DioceseId = @DioceseId AND g.IsDeleted = 0)),
              (12, N'Families in the parishes', @Families),
              (13, N'Members in the parishes', @Members),
              (14, N'Congregations present', @Congregations)) AS v (Ord, Label, Number)
        WHERE v.Number IS NOT NULL
        ORDER BY v.Ord;
        SET @Total = @@ROWCOUNT;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_DioceseGetRecentAnnouncements
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_DioceseGetRecentAnnouncements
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

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 5) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(@DioceseId, NULL, NULL) AS t;

        DECLARE @AdminRoleId int = 1, @BishopRoleId int = 4, @AllCode int = -1;
        DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

        DECLARE @SeesAll bit = CASE WHEN EXISTS (SELECT 1 FROM @Held WHERE RoleId IN (@AdminRoleId, @BishopRoleId)) THEN 1 ELSE 0 END;
        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL);

        -- the Dashboard rule: a live diocese announcement of THIS diocese that has started and has not ended; the audience rule of Diocese.usp_Announcement_Manage without the ministry-head audience
        INSERT INTO @Visible (Id, DateFrom)
        SELECT a.Id, a.DateFrom
        FROM dbo.Announcement AS a
        WHERE a.DioceseId = @DioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0
          AND a.DateFrom <= @Day AND (a.DateTo IS NULL OR a.DateTo >= @Day)
          AND (@SeesAll = 1 OR a.CreatedBy = @UserId
               OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND (aa.AudienceId = @AllCode OR aa.AudienceId IN (SELECT RoleId FROM @Held))))
        OPTION (RECOMPILE);
        SET @Total = @@ROWCOUNT;

        INSERT INTO @Rows (Label, Detail, OnDate, EndDate)
        SELECT TOP (@Take) a.Title, LEFT(a.Content, 2000), a.DateFrom, a.DateTo
        FROM @Visible AS v
        INNER JOIN dbo.Announcement AS a ON a.Id = v.Id
        ORDER BY v.DateFrom DESC, v.Id DESC;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_DioceseGetBirthdays
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_DioceseGetBirthdays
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

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Withheld int = 0, @Zone nvarchar(50) = NULL, @PeriodStart date = NULL, @PeriodEnd date = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    -- the pages of the people, as Diocese.usp_Dashboard_Get: Pastors 14, Religious Men 15, Religious Women 16, Staff 17, Seminarians 43
    IF NOT EXISTS (SELECT 1 FROM (VALUES (14), (15), (16), (17), (43)) AS f (FeatureId) WHERE AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, f.FeatureId) IN (1, 2))
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(@DioceseId, NULL, NULL) AS t;
        SELECT @PeriodStart = p.PeriodStart, @PeriodEnd = p.PeriodEnd FROM AIAssistant.fn_DataTool_Period(@Day, @Period, 'month') AS p;

        DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
        DECLARE @Window TABLE (Occurs date NOT NULL, MonthDay smallint NOT NULL, PRIMARY KEY (Occurs, MonthDay));
        DECLARE @Hits TABLE (Occurs date NOT NULL, Name nvarchar(201) NULL, RoleName nvarchar(50) NULL, IsAdult bit NOT NULL, SortName nvarchar(201) NOT NULL, SortId int NOT NULL);

        INSERT INTO @Window (Occurs, MonthDay)
        SELECT d.Occurs, CONVERT(smallint, DATEPART(month, d.Occurs) * 100 + DATEPART(day, d.Occurs))
        FROM (SELECT TOP (DATEDIFF(DAY, @PeriodStart, @PeriodEnd) + 1) DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @PeriodStart) AS Occurs FROM sys.all_objects) AS d;

        -- in a year that is not a leap year, 29 February (code 229) is celebrated on 28 February
        INSERT INTO @Window (Occurs, MonthDay)
        SELECT w.Occurs, 229 FROM @Window AS w
        WHERE DATEPART(month, w.Occurs) = 2 AND DATEPART(day, w.Occurs) = 28 AND DATEPART(day, EOMONTH(w.Occurs)) = 28;

        -- clergy and diocese staff
        INSERT INTO @Hits (Occurs, Name, RoleName, IsAdult, SortName, SortId)
        SELECT w.Occurs,
               CASE WHEN a.IsAdult = 1 THEN u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END END,
               CASE WHEN a.IsAdult = 1 THEN r.Name END, a.IsAdult, ISNULL(u.LastName, N'') + N' ' + u.FirstName, u.Id
        FROM @Window AS w
        INNER JOIN Diocese.Person AS p ON p.DioceseId = @DioceseId AND p.BirthMonthDay = w.MonthDay AND p.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = p.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        CROSS APPLY (SELECT CAST(CASE WHEN p.BirthDate > @Day OR p.BirthDate < CONVERT(date, '19000101') THEN 0 WHEN DATEADD(YEAR, 18, p.BirthDate) <= @Day THEN 1 ELSE 0 END AS bit) AS IsAdult) AS a
        WHERE p.BirthDate <= w.Occurs
          AND (u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId) OR EXISTS (SELECT 1 FROM Diocese.Staff AS s WHERE s.UserId = p.UserId AND s.IsDeleted = 0))
        OPTION (RECOMPILE);

        -- religious men, religious women and seminarians
        INSERT INTO @Hits (Occurs, Name, RoleName, IsAdult, SortName, SortId)
        SELECT w.Occurs,
               CASE WHEN a.IsAdult = 1 THEN rp.FirstName + N' ' + rp.LastName END,
               CASE WHEN a.IsAdult = 1 THEN r.Name END, a.IsAdult, rp.LastName + N' ' + rp.FirstName, rp.Id
        FROM @Window AS w
        INNER JOIN dbo.ReligiousPerson AS rp ON rp.DioceseId = @DioceseId AND rp.BirthMonthDay = w.MonthDay AND rp.IsDeleted = 0
        INNER JOIN dbo.Role AS r ON r.Id = rp.RoleId
        CROSS APPLY (SELECT CAST(CASE WHEN rp.DateOfBirth > @Day OR rp.DateOfBirth < CONVERT(date, '19000101') THEN 0 WHEN DATEADD(YEAR, 18, rp.DateOfBirth) <= @Day THEN 1 ELSE 0 END AS bit) AS IsAdult) AS a
        WHERE rp.DateOfBirth <= w.Occurs
        OPTION (RECOMPILE);

        SELECT @Total = COUNT(1), @Withheld = ISNULL(SUM(CASE WHEN h.IsAdult = 0 THEN 1 ELSE 0 END), 0) FROM @Hits AS h;

        INSERT INTO @Rows (Label, Detail, OnDate)
        SELECT TOP (@Take) h.Name, h.RoleName, h.Occurs
        FROM @Hits AS h
        WHERE h.IsAdult = 1
        ORDER BY h.Occurs, h.SortName, h.SortId;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, @Withheld AS WithheldCount, @PeriodStart AS PeriodStart, @PeriodEnd AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_DioceseFindParish
-- ======================================================================================================================================================
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_DioceseFindParish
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

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);
    DECLARE @CanParish bit = CASE WHEN AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 10) IN (1, 2) THEN 1 ELSE 0 END;
    DECLARE @CanMission bit = CASE WHEN AIAssistant.fn_DataTool_Right(N'diocese', @DioceseId, 0, @UserId, @RoleId, 11) IN (1, 2) THEN 1 ELSE 0 END;

    IF @CanParish = 0 AND @CanMission = 0
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Text nvarchar(100) = LTRIM(RTRIM(@Search));
        IF LEN(@Text) >= 2
        BEGIN
            -- a name that starts with the text, or a word of it that does; the wildcards of the typed text are escaped
            DECLARE @Starts nvarchar(210) = REPLACE(REPLACE(REPLACE(@Text, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%';
            DECLARE @WordStarts nvarchar(215) = N'% ' + @Starts;
            DECLARE @Found TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL, MainParishId int NULL);

            INSERT INTO @Found (Id, Name, MainParishId)
            SELECT p.Id, p.Name, p.MainParishId
            FROM dbo.Parish AS p
            WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0
              AND ((p.MainParishId IS NULL AND @CanParish = 1) OR (p.MainParishId IS NOT NULL AND @CanMission = 1))
              AND (p.Name LIKE @Starts OR p.Name LIKE @WordStarts)
            OPTION (RECOMPILE);
            SET @Total = @@ROWCOUNT;

            INSERT INTO @Rows (Label, Detail)
            SELECT TOP (@Take) f.Name + CASE WHEN f.MainParishId IS NULL THEN N'' ELSE N' (mission parish)' END,
                   CONCAT_WS(N'; ', CONCAT_WS(N', ', p.City, st.Name),
                             CASE WHEN pastor.Id IS NULL THEN NULL ELSE N'Pastor: ' + pastor.FirstName + CASE WHEN pastor.LastName IS NULL THEN N'' ELSE N' ' + pastor.LastName END END,
                             CASE WHEN p.Mobile = N'' THEN NULL ELSE N'Phone: ' + p.Mobile END)
            FROM @Found AS f
            INNER JOIN dbo.Parish AS p ON p.Id = f.Id
            LEFT JOIN dbo.State AS st ON st.Id = p.StateId
            LEFT JOIN dbo.UserDetails AS pastor ON pastor.Id = p.PastorId AND pastor.IsDeleted = 0
            ORDER BY f.Name, f.Id;
        END
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO

-- ======================================================================================================================================================
-- usp_DataTool_DioceseGetUpcomingEvents
-- ======================================================================================================================================================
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

-- AI data answers, phase 3 (owner request 2026-12-10): the Diocese and Parish portal chat can answer a question with DATA of the signed-in diocese or parish ("give me the Bishop's message", "how many members have
-- a birthday this month"), read-only, through a fixed set of curated tools. THIS script holds what every tool shares; the tools are scripts 076 (Diocese portal) and 077 (Parish portal).
-- Rules that hold for every tool (design file CATHOLIC-CONNECT-AI-DESIGN.md sections 9, 11 and decision E2):
--   * NO model-written SQL. The model only picks a tool by name and gives a period, a small limit and a short search text; the service validates them. The scope (portal, diocese, parish, user, role) is passed by the
--     service from the signed-in user's token, never from the model or the request body, and every tool procedure re-checks the Read right of the user's role on the portal feature(s) of the page that shows the
--     same data (fn_DataTool_Right mirrors Diocese.usp_ModuleRight_GetAccess and Parish.usp_ModuleRight_GetAccess exactly, fail closed).
--   * Operational data only: counts, dates, titles, published messages and announcements, names of ADULT people for birthdays. Never returned: sacramental records, minors' names or details (under 18 or an
--     implausible date of birth: counted in the total, never named), donor or giving amounts, ID numbers, passwords, tokens, addresses, phones or e-mail of people, the YEAR of a date of birth.
--   * Every tool procedure has the same parameters (@DioceseId, @ParishId, @UserId, @RoleId, @Period, @Limit, @Search, @Today) and returns two result sets: 1 the header (Outcome 1 Ok or 2 Denied, TotalCount
--     = the real number of matching rows, WithheldCount = rows counted but not shown by name, PeriodStart, PeriodEnd, TimeZoneId) and 2 the rows (Label, Detail, OnDate, EndDate, Number), at most @Limit rows (below 1 or NULL = 20, above 50 = 50: the hard cap).
--     @Today is for tests only (the diocese-local day replaces it when it is NULL); the service never passes it.
-- Objects of THIS script:
--   AIAssistant.DataToolExecution          the audit of one tool run: account, user, portal, tool code, outcome (1 Success, 2 Denied, 3 Error), rows returned, duration, conversation id. It NEVER holds the returned
--                                          data, a name, the arguments or any free text (the procedure refuses a tool code that is not a plain code). Rows are not purged by the retention job yet (no personal data in them).
--   AIAssistant.usp_DataToolAudit_Manage   @ActionId 1 = add one row (the repository passes the values the service computed; the account comes from the access check, the user from the token).
--   AIAssistant.fn_DataTool_Today          the diocese-local calendar day (the seven USA zones of dbo.Diocese.TimeZoneId, script 159; the parish uses its diocese's zone; UTC when none is set: nothing is assumed;
--                                          precedent Parish.fn_StoreToday, script 578).
--   AIAssistant.fn_DataTool_Period         the period of a tool: today, week (Monday to Sunday of the current week), month (first to last day of the current month) or next30 (today and the 29 days after).
--   AIAssistant.fn_DataTool_Right          the access right (0 none, 1 Read/Write, 2 Read Only) of the user's role on one feature of the portal, read fresh from the database like the portals' own access check.
--   AIAssistant.usp_DataTool_Rights        the features, among a comma list the service gives, on which the user's role holds a Read right (the service uses it to offer a tool only when the right exists).
-- Depends on 001 (schema), dbo.Diocese (TimeZoneId, script 159), dbo.Parish, dbo.UserDetails, dbo.UserRole, Diocese.ModuleRight, Parish.ModuleRight, Parish.ModuleFeature (2.Script). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.DataToolExecution', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.DataToolExecution
    (
        Id             bigint       IDENTITY(1, 1) NOT NULL,
        AccountId      int          NOT NULL,
        UserId         int          NOT NULL,
        PortalCode     varchar(10)  NOT NULL,
        ToolCode       varchar(60)  NOT NULL,
        Outcome        tinyint      NOT NULL,
        ResultRows     int          NOT NULL CONSTRAINT DF_DataToolExecution_ResultRows DEFAULT 0,
        DurationMs     int          NOT NULL CONSTRAINT DF_DataToolExecution_DurationMs DEFAULT 0,
        ConversationId bigint       NULL,
        CreatedAt      datetime2    NOT NULL CONSTRAINT DF_DataToolExecution_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_DataToolExecution PRIMARY KEY (Id),
        CONSTRAINT CK_DataToolExecution_Outcome CHECK (Outcome IN (1, 2, 3)),
        CONSTRAINT CK_DataToolExecution_Portal CHECK (PortalCode IN ('diocese', 'parish'))
    );
    CREATE INDEX IX_DataToolExecution_Account ON AIAssistant.DataToolExecution (AccountId, CreatedAt DESC) INCLUDE (ToolCode, Outcome);
END;
GO

-- AIAssistant.usp_DataToolAudit_Manage: @ActionId 1 = add one audit row (the only action; any other value THROWs 50001). Returns the new Id. The tool code must be a plain code (letters, digits, underscore): a value
-- with anything else is refused (THROW 50003), so a name or a free text can never reach the audit. Indexes used: PK_DataToolExecution (insert only).
CREATE OR ALTER PROCEDURE AIAssistant.usp_DataToolAudit_Manage
    @ActionId       int,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @PortalCode     varchar(10)   = NULL,
    @ToolCode       varchar(60)   = NULL,
    @Outcome        tinyint       = NULL,
    @ResultRows     int           = 0,
    @DurationMs     int           = 0,
    @ConversationId bigint        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId <> 1
        THROW 50001, 'Unknown ActionId.', 1;

    IF @AccountId IS NULL OR @UserId IS NULL OR @PortalCode IS NULL OR @ToolCode IS NULL OR @Outcome IS NULL
       OR LEN(@ToolCode) = 0 OR @ToolCode LIKE '%[^A-Za-z0-9_]%'
        THROW 50003, 'The audit row needs an account, a user, a portal, a plain tool code and an outcome.', 1;

    INSERT INTO AIAssistant.DataToolExecution (AccountId, UserId, PortalCode, ToolCode, Outcome, ResultRows, DurationMs, ConversationId)
    VALUES (@AccountId, @UserId, @PortalCode, @ToolCode, @Outcome, CASE WHEN @ResultRows < 0 THEN 0 ELSE @ResultRows END, CASE WHEN @DurationMs < 0 THEN 0 ELSE @DurationMs END, @ConversationId);

    SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
END
GO

-- AIAssistant.fn_DataTool_Today: the diocese-local calendar day and the zone that gave it. @ParishId > 0 (the Parish portal) takes the zone of the parish's diocese, otherwise @DioceseId is used. The seven USA
-- zones of dbo.Diocese.TimeZoneId map to their Windows names; no zone (NULL) is the UTC day and TimeZoneId says UTC. @UtcNow NULL = now (the parameter exists so a test can place the clock).
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Today (@DioceseId int, @ParishId int, @UtcNow datetime2(0))
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN z.WindowsId IS NULL THEN CAST(COALESCE(@UtcNow, SYSUTCDATETIME()) AS date)
                     ELSE CAST(COALESCE(@UtcNow, SYSUTCDATETIME()) AT TIME ZONE N'UTC' AT TIME ZONE z.WindowsId AS date) END AS date) AS Today,
           CAST(COALESCE(z.IanaId, N'UTC') AS nvarchar(50)) AS TimeZoneId
    FROM (SELECT 1 AS One) AS o
    LEFT JOIN dbo.Parish AS p ON p.Id = @ParishId AND @ParishId > 0
    LEFT JOIN dbo.Diocese AS d ON d.Id = COALESCE(p.DioceseId, @DioceseId)
    LEFT JOIN (VALUES (N'America/New_York', N'Eastern Standard Time'), (N'America/Chicago', N'Central Standard Time'), (N'America/Denver', N'Mountain Standard Time'),
                      (N'America/Phoenix', N'US Mountain Standard Time'), (N'America/Los_Angeles', N'Pacific Standard Time'), (N'America/Anchorage', N'Alaskan Standard Time'),
                      (N'Pacific/Honolulu', N'Hawaiian Standard Time')) AS z (IanaId, WindowsId) ON z.IanaId = d.TimeZoneId
);
GO

-- AIAssistant.fn_DataTool_Period: the first and last day of a period for a given local day. Codes: today, week (Monday to Sunday of the week that holds @Today), month (the calendar month of @Today), next30 (@Today and the
-- 29 days after it). An unknown or empty @Period uses @DefaultPeriod, and an unknown default is next30. Returns PeriodCode, PeriodStart, PeriodEnd (the window is at most 31 days).
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Period (@Today date, @Period varchar(10), @DefaultPeriod varchar(10))
RETURNS TABLE
AS
RETURN
(
    SELECT x.PeriodCode,
           CASE x.PeriodCode WHEN 'today' THEN @Today WHEN 'week' THEN w.WeekStart WHEN 'month' THEN DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1) ELSE @Today END AS PeriodStart,
           CASE x.PeriodCode WHEN 'today' THEN @Today WHEN 'week' THEN DATEADD(DAY, 6, w.WeekStart) WHEN 'month' THEN EOMONTH(@Today) ELSE DATEADD(DAY, 29, @Today) END AS PeriodEnd
    FROM (SELECT CASE WHEN @Period IN ('today', 'week', 'month', 'next30') THEN @Period WHEN @DefaultPeriod IN ('today', 'week', 'month', 'next30') THEN @DefaultPeriod ELSE 'next30' END AS PeriodCode) AS x
    CROSS APPLY (SELECT DATEADD(DAY, -(DATEDIFF(DAY, CONVERT(date, '19000101'), @Today) % 7), @Today) AS WeekStart) AS w
);
GO

-- AIAssistant.fn_DataTool_Right: the access right of a user's role on one portal feature: 1 Read/Write, 2 Read Only, 0 none (also when there is no right row, the account is not allowed, or the portal is unknown).
-- It repeats the portals' own check so the answer is the same as the page's:
--   diocese  = Diocese.usp_ModuleRight_GetAccess: the account must be in @DioceseId, active, unlocked, not deleted, allowed in the Diocese portal and hold @RoleId (primary role or dbo.UserRole); the right is the
--              Diocese.ModuleRight row of (diocese, role, feature), none = 0.
--   parish   = Parish.usp_ModuleRight_GetAccess: the account must be in @ParishId (a parish that is not deleted), active, unlocked, not deleted, allowed in the Parish portal (or the parish administrator) and hold @RoleId;
--              the right is the parish's own row, else the default row (ParishId NULL), else 0; the feature must also be active (the menu shows only active features).
-- @PortalCode is diocese or parish (the Portal claim of the token). The scalar function reads a handful of indexed rows once per call.
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Right (@PortalCode varchar(10), @DioceseId int, @ParishId int, @UserId int, @RoleId int, @FeatureId int)
RETURNS tinyint
AS
BEGIN
    DECLARE @Right tinyint = 0;

    IF @UserId > 0 AND @RoleId > 0 AND @FeatureId > 0
    BEGIN
        IF @PortalCode = 'diocese' AND @DioceseId > 0
        BEGIN
            SELECT @Right = ISNULL((SELECT mr.AccessRight
                                    FROM Diocese.ModuleRight AS mr
                                    WHERE mr.DioceseId = @DioceseId AND mr.RoleId = @RoleId AND mr.FeatureId = @FeatureId
                                      AND EXISTS (SELECT 1
                                                  FROM dbo.UserDetails AS u
                                                  WHERE u.Id = @UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1
                                                    AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId)))),
                                   CAST(0 AS tinyint));
        END
        ELSE IF @PortalCode = 'parish' AND @ParishId > 0
        BEGIN
            IF EXISTS (SELECT 1
                       FROM dbo.UserDetails AS u
                       INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
                       WHERE u.Id = @UserId AND u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0
                         AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id)
                         AND (u.PrimaryRoleId = @RoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @RoleId)))
               AND EXISTS (SELECT 1 FROM Parish.ModuleFeature AS f WHERE f.Id = @FeatureId AND f.IsActive = 1)
                SELECT @Right = COALESCE((SELECT pr.AccessRight FROM Parish.ModuleRight AS pr WHERE pr.ParishId = @ParishId AND pr.RoleId = @RoleId AND pr.FeatureId = @FeatureId),
                                         (SELECT dr.AccessRight FROM Parish.ModuleRight AS dr WHERE dr.ParishId IS NULL AND dr.RoleId = @RoleId AND dr.FeatureId = @FeatureId),
                                         0);
        END
    END

    RETURN @Right;
END
GO

-- AIAssistant.usp_DataTool_Rights: of the comma list @FeatureIds (at most about 40 ids), the features on which the user's role holds a Read right (Read/Write or Read Only), one column FeatureId. The service passes the
-- features its tools need and offers a tool only when one of its features comes back; an unknown portal, an unknown account or a role that is not held gives no row. Indexes used: UX_ModuleRight (the right rows) and
-- PK_UserDetails (the account), a few seeks per feature.
CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_Rights
    @PortalCode varchar(10),
    @DioceseId  int,
    @ParishId   int          = NULL,
    @UserId     int,
    @RoleId     int,
    @FeatureIds varchar(200)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT f.FeatureId
    FROM (SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) AS FeatureId FROM STRING_SPLIT(@FeatureIds, ',') AS s) AS f
    WHERE f.FeatureId IS NOT NULL
      AND AIAssistant.fn_DataTool_Right(@PortalCode, @DioceseId, ISNULL(@ParishId, 0), @UserId, @RoleId, f.FeatureId) IN (1, 2)
    ORDER BY f.FeatureId;
END
GO

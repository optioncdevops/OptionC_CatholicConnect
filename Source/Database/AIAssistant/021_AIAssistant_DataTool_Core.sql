-- AIAssistant script 021: what every data tool of the chat shares: the audit and the right check.
-- usp_DataToolAudit_Manage, usp_DataTool_Rights.
-- Depends on: 006, 010; needs dbo.Diocese.TimeZoneId.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_DataToolAudit_Manage
-- ======================================================================================================================================================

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

-- ======================================================================================================================================================
-- usp_DataTool_Rights
-- ======================================================================================================================================================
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

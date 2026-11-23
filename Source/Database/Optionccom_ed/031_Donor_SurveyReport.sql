-- Survey answered details and the survey reports (Admin Survey Report, SuperAdmin Default Survey Report) with the rows of the Excel export
-- (Donor phase 5 slice C, PHASE.md 1.1 "Reports (D-B.17, D-B.15)"; items D-B.15, D-B.17). Legacy re-specified (read with OBJECT_DEFINITION and
-- the page scripts, analysis Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md 1.6, 1.8): the inline get-survey-questions over
-- the view Donor.SurveyAnsweredDetails, Donor.FetchSurveyReportDetails, Donor.FetchDefaultSurveyReportDetails, Donor.SurveyOptionBasedValuesGet,
-- the functions Donor.SurveyDonoransweredPercentage and Donor.SurveyQuestionAnsweredCount.
-- Not carried over (defects 1, 7, 14, 20, 26): no organisation scope (any role read any survey and the default report of every organisation);
-- comma-joined strings and '$'-split positions (counts by option id now, no string split at read time); cursors and integer division; HTML built
-- in SQL; CASE filters; SELECT *; deleted surveys in the picker; removed questions shown unmarked; EMS rows mixed in; no paging.
-- Kept from the legacy: per question the answered count and per option its count and percentage; the respondents of an option (the legacy
-- fetch-options-values); the Admin sees his organisation's surveys and the default survey for his own events (the legacy Default Survey tab), the
-- SuperAdmin the default survey across all events; removed questions that have answers stay in the report, now marked.
--
-- Objects:
--   Donor.usp_SurveyReport_Manage (@UserId, @OrgId and @RoleId of the token; a survey in scope is a live, non-EMS survey: for an Admin
--       (@RoleId 2) an event survey of @OrgId, or the default survey limited to the answers of @OrgId's events; for the SuperAdmin (@RoleId 1)
--       the default survey with every answer), @ActionId in ascending order with no gaps:
--       1 = survey picker (DefaultNumber.One): the surveys in scope (SurveyId, SurveyTitle, IsDefault); for an Admin the default survey only when
--           it has answers for his events. Bounded.
--       2 = summary (DefaultNumber.Two; @SurveyId, @EventId and @QuestionId optional): result set 1 the header (no row out of scope); 2 the events
--           with answers in scope (EventId, EventName); 3 the questions (live ones and removed ones with answers; IsRemoved; AnsweredCount =
--           distinct donor and event); 4 their options (OptionId, QuestionId, OptionText, AnsweredCount, Percentage = count / the question's
--           AnsweredCount x 100 rounded to 2 decimals).
--       3 = respondents (DefaultNumber.Three; paged; @SurveyId, @EventId, @QuestionId, @OptionId optional; @OptionId only with @QuestionId):
--           result set 1 the survey (SurveyId; no row out of scope); 2 one row per donor and event in scope (DonorId, DonorName, EventId,
--           EventName); sort name (default), event; search = first or last name prefix; result set 3 TotalCount; result set 4 the answers of the
--           page's rows (DonorId, EventId, QuestionId, AnswerText, OptionId).
--       4 = export (DefaultNumber.Four; @SurveyId, @EventId): result sets 1 to 4 as 2 (no question filter), 5 the respondents (at most
--           10,000, by name), 6 their answers.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: IX_QuestionDetails_SurveyId, IX_DonorAnsweredDetails_QuestionId_EventId, IX_SurveyAnswerOption_OptionId,
-- UX_SurveyOption_QuestionId_SortOrder, IX_SurveyDetails_OrgId_IsDeleted (029), the primary keys.
-- Plan check (2026-11-18, SET STATISTICS IO ON, real data): see the phase 5 LOG.md. The 100,000-row seed of rule 0.28 is waived by the owner.
-- Depends on: 013 (Donor.Event), 029 (the option tables). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyReport_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @QuestionId     int           = NULL,
    @OptionId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Role int = ISNULL(@RoleId, 0), @DefaultId int, @Found int, @IsDefault bit, @ScopeOrg int;

    SELECT TOP (1) @DefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
    ORDER BY s.SurveyId;

    IF @ActionId = 1        -- survey picker
    BEGIN
        SELECT x.SurveyId, x.SurveyTitle, x.IsDefault
        FROM
        (
            SELECT s.SurveyId, s.SurveyTitle, CAST(0 AS bit) AS IsDefault
            FROM Survey.SurveyDetails AS s
            WHERE @Role = 2 AND @OrgId > 0 AND s.OrgId = @OrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
            UNION ALL
            SELECT s.SurveyId, s.SurveyTitle, CAST(1 AS bit)
            FROM Survey.SurveyDetails AS s
            WHERE s.SurveyId = @DefaultId
              AND (@Role = 1
                   OR (@Role = 2 AND @OrgId > 0
                       AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                                   INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
                                   WHERE q.SurveyId = @DefaultId AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)))
        ) AS x
        ORDER BY x.IsDefault, x.SurveyTitle, x.SurveyId;
        RETURN;
    END

    IF @ActionId NOT IN (2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @Found = s.SurveyId, @IsDefault = ISNULL(s.IsDefault, 0)
    FROM Survey.SurveyDetails AS s
    WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
      AND ((@Role = 2 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0) OR s.SurveyId = @DefaultId))
           OR (@Role = 1 AND s.SurveyId = @DefaultId));

    SET @ScopeOrg = CASE WHEN @Role = 2 AND @IsDefault = 1 THEN @OrgId END;

    -- every answer in scope (any event), then the answers of the chosen event
    CREATE TABLE #All (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, Answer varchar(100) NOT NULL);

    INSERT INTO #All (AnswerId, QuestionId, DonorId, EventId, Answer)
    SELECT a.AnswerId, a.QuestionId, a.DonorId, ISNULL(a.EventId, 0), a.Answer
    FROM Survey.QuestionDetails AS q
    INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
    LEFT JOIN Donor.Event AS e ON e.EventId = a.EventId
    WHERE q.SurveyId = @Found AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
      AND (@ScopeOrg IS NULL OR e.OrgId = @ScopeOrg);

    CREATE TABLE #Ans (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, Answer varchar(100) NOT NULL);

    INSERT INTO #Ans (AnswerId, QuestionId, DonorId, EventId, Answer)
    SELECT x.AnswerId, x.QuestionId, x.DonorId, x.EventId, x.Answer FROM #All AS x WHERE @EventId IS NULL OR x.EventId = @EventId;

    IF @ActionId IN (2, 4)  -- the summary: header, events, questions, options
    BEGIN
        CREATE TABLE #Questions (QuestionId int NOT NULL PRIMARY KEY, AnsweredCount int NOT NULL);

        INSERT INTO #Questions (QuestionId, AnsweredCount)
        SELECT q.QuestionId, ISNULL(c.AnsweredCount, 0)
        FROM Survey.QuestionDetails AS q
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount FROM (SELECT DISTINCT n.DonorId, n.EventId FROM #Ans AS n WHERE n.QuestionId = q.QuestionId) AS r) AS c
        WHERE q.SurveyId = @Found
          AND (ISNULL(q.IsDeleted, 0) = 0 OR EXISTS (SELECT 1 FROM #All AS x WHERE x.QuestionId = q.QuestionId))
          AND (@ActionId = 4 OR @QuestionId IS NULL OR q.QuestionId = @QuestionId);

        SELECT s.SurveyId, s.SurveyTitle FROM Survey.SurveyDetails AS s WHERE s.SurveyId = @Found;

        SELECT e.EventId, e.EventName
        FROM (SELECT DISTINCT x.EventId FROM #All AS x) AS d
        INNER JOIN Donor.Event AS e ON e.EventId = d.EventId
        ORDER BY e.EventName, e.EventId;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType,
               CAST(ISNULL(q.IsDeleted, 0) AS bit) AS IsRemoved, t.AnsweredCount
        FROM #Questions AS t
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = t.QuestionId
        ORDER BY CASE WHEN ISNULL(q.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText, ISNULL(c.AnsweredCount, 0) AS AnsweredCount,
               CAST(CASE WHEN t.AnsweredCount = 0 THEN 0 ELSE ROUND(ISNULL(c.AnsweredCount, 0) * 100.0 / t.AnsweredCount, 2) END AS decimal(5, 2)) AS Percentage
        FROM #Questions AS t
        INNER JOIN Donor.SurveyOption AS o ON o.QuestionId = t.QuestionId
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount
                     FROM (SELECT DISTINCT n.DonorId, n.EventId
                           FROM #Ans AS n
                           INNER JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = n.AnswerId
                           WHERE x.OptionId = o.OptionId) AS r) AS c
        ORDER BY o.QuestionId, o.SortOrder;
    END

    IF @ActionId IN (3, 4)  -- the respondents and their answers
    BEGIN
        CREATE TABLE #Resp (RowNo int IDENTITY(1, 1) NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, DonorName varchar(110) NOT NULL,
                            EventName nvarchar(50) NULL, PRIMARY KEY (DonorId, EventId));
        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, DonorId int NOT NULL, EventId int NOT NULL);

        INSERT INTO #Resp (DonorId, EventId, DonorName, EventName)
        SELECT d.DonorId, d.EventId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), ''), e.EventName
        FROM (SELECT DISTINCT n.DonorId, n.EventId
              FROM #Ans AS n
              WHERE (@ActionId = 4 OR @QuestionId IS NULL OR n.QuestionId = @QuestionId)
                AND (@ActionId = 4 OR @OptionId IS NULL
                     OR EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS x WHERE x.AnswerId = n.AnswerId AND x.OptionId = @OptionId))) AS d
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId
        LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId
        WHERE @ActionId = 4 OR @Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%';

        IF @ActionId = 3
            SELECT @Found AS SurveyId WHERE @Found IS NOT NULL;

        IF @ActionId = 3
            INSERT INTO #Page (DonorId, EventId)
            SELECT r.DonorId, r.EventId
            FROM #Resp AS r
            ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN r.EventName END ASC,
                     CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN r.EventName END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'event' AND @SortDescending = 0 THEN r.DonorName END ASC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'event' AND @SortDescending = 1 THEN r.DonorName END DESC,
                     r.DonorId, r.EventId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE
            INSERT INTO #Page (DonorId, EventId)
            SELECT TOP (10000) r.DonorId, r.EventId FROM #Resp AS r ORDER BY r.DonorName, r.DonorId, r.EventId;

        SELECT r.DonorId, r.DonorName, r.EventId, r.EventName
        FROM #Page AS p
        INNER JOIN #Resp AS r ON r.DonorId = p.DonorId AND r.EventId = p.EventId
        ORDER BY p.RowNo;

        IF @ActionId = 3
            SELECT COUNT(1) AS TotalCount FROM #Resp;

        SELECT n.DonorId, n.EventId, n.QuestionId, CASE WHEN x.OptionId IS NULL THEN NULLIF(n.Answer, '') END AS AnswerText, x.OptionId
        FROM #Page AS p
        INNER JOIN #Ans AS n ON n.DonorId = p.DonorId AND n.EventId = p.EventId
        LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = n.AnswerId
        ORDER BY p.RowNo, n.QuestionId, x.OptionId;
    END
END
GO

-- Answering a survey in Donor: the survey offered for an event after a donation, the save of the answers by option id, the donor's answered
-- surveys and his read-only answers (Donor phase 5 slice B, PHASE.md 1.1 "Which survey an event offers", "Answering (G5)", "Donor Survey page",
-- Q1, Q2; item D-B.16). Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis
-- Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md 1.3, 1.7): Donor.GetSurveyQuestionDetails (the survey of an event),
-- Donor.SaveSurveyResult (the save), Donor.FetchSurveyQuestions with @DonorId (my answered surveys), Donor.FetchAdminSurvey 1 (my answers).
-- Not carried over (defects 1, 7 to 9, 26): the donor from the browser; answers stored as '$'-joined option positions; no check of the question,
-- the survey, the event or earlier answers (the 2 legacy duplicates stay, no new one can be written); the event of a donor-page save stored as 0;
-- no organisation, licence or membership check on the survey of an event; EMS rows mixed in.
-- Kept from the legacy: one Survey.DonorAnsweredDetails row per answered question (Answer = the text of a Textbox answer, '' for a choice
-- answer, whose options go to Donor.SurveyAnswerOption); the event's switch of phase 4 (Donor.EventFundRaisingStatus.IsEventSurvey; no row = 0)
-- picks the event's own live survey (1) or the default survey (0); only the questions that were answered are stored ("Please answer any one
-- question."); a text answer is at most 100 characters (the column); the donor's Survey page lists the surveys he answered, by event.
-- New (owner Q1): the kind the event's switch picks is offered only when the organisation has it enabled in Survey.SurveySetting (no row = both
-- enabled). New (owner Q2): a survey shared with the donor (Survey.DonorSurveySharedDetails, script 032) can be answered for its event.
--
-- Objects:
--   Donor.SurveyAnswerList (QuestionId int, OptionId int NULL, AnswerText varchar(100) NULL)  table type of ActionId 2: one row per text answer,
--       one row per chosen option of a choice answer.
--   Donor.usp_SurveyAnswer_Manage (Donor; @UserId of the token), @ActionId in ascending order with no gaps:
--       1 = the survey offered for an event (DefaultNumber.One; @EventId): result set 1 the event (no row when the caller may not see it: a
--           fund-raising, not-deleted, not-Suspended event of an organisation where he is an accepted, not-deleted, subscribed member with an
--           active licence; the phase-4 rule); result set 2 the survey header (SurveyId, SurveyTitle, EventId, EventName, HasImage) when one is
--           offered (the kind of the event's switch, enabled for the organisation, a live survey with a live question, not answered by the caller
--           for this event yet); result sets 3 and 4 its live questions and their options.
--       2 = save (DefaultNumber.Two; @SurveyId, @EventId, @Answers): outcome 2 when the survey is neither the one offered for the event nor an
--           event survey of that event shared with the caller, or an answer names a question that is not a live question of the survey or an
--           option that is not of its question; 7 when the caller answered the survey for the event already (read under UPDLOCK, HOLDLOCK);
--           9 when a Single Choice question has more than one option; 8 when a Textbox answer has no text or has options, or a choice answer has
--           text or no option; else, in one transaction, one Survey.DonorAnsweredDetails row per answered question and the chosen options.
--           Answer: Outcome.
--       3 = my answered surveys (DefaultNumber.Three; paged): one row per survey and event the caller answered (live, non-EMS surveys; SurveyId,
--           SurveyTitle, EventId, EventName, HasImage); search = title prefix; sort event (default), title; result set 2 TotalCount.
--       4 = my answers (DefaultNumber.Four; @SurveyId, @EventId): result set 1 the header when the caller answered the survey for the event, 2
--           the live questions and the removed questions he answered (IsRemoved), 3 their options, 4 his answers (QuestionId, AnswerText,
--           OptionId; one row per chosen option).
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes: the Application enum SurveyOutcome (script 029).
-- Indexes relied on: IX_DonorAnsweredDetails_DonorId_EventId, IX_DonorAnsweredDetails_QuestionId_EventId, IX_QuestionDetails_SurveyId,
-- IX_SurveyDetails_EventId, UX_SurveyOption_QuestionId_SortOrder, UX_SurveySetting_OrgId (029), UX_EventFundRaisingStatus_OrgId_EventId (024),
-- IX_Ref_DonorDetails_DonorId (004), the primary keys.
-- Plan check (2026-11-18, SET STATISTICS IO ON, real data): see the phase 5 LOG.md. The 100,000-row seed of rule 0.28 is waived by the owner.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event), 029 (the option tables). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF TYPE_ID(N'Donor.SurveyAnswerList') IS NULL
    CREATE TYPE Donor.SurveyAnswerList AS TABLE
    (
        QuestionId int          NOT NULL,
        OptionId   int          NULL,
        AnswerText varchar(100) NULL
    );
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyAnswer_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @Answers        Donor.SurveyAnswerList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @Kind int, @DefaultOn int, @EventOn int, @Offered int, @Allowed int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the survey offered for a visible event (1, 2): the event's switch, the organisation's setting, a live survey with a live question
    IF @ActionId IN (1, 2)
    BEGIN
        INSERT INTO @Orgs (OrganizationId)
        SELECT DISTINCT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT @EventOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g);

        IF @EventOrgId IS NOT NULL
        BEGIN
            SELECT @Kind = ISNULL(fs.IsEventSurvey, 0) FROM Donor.EventFundRaisingStatus AS fs WHERE fs.OrgId = @EventOrgId AND fs.EventId = @EventId;
            SELECT @DefaultOn = ISNULL(r.Isdefault, 0), @EventOn = ISNULL(r.Isevent, 0)
            FROM Survey.SurveySetting AS r
            WHERE r.OrgId = @EventOrgId AND ISNULL(r.Isdeleted, 0) = 0;

            IF ISNULL(@Kind, 0) = 1 AND ISNULL(@EventOn, 1) = 1
                SELECT TOP (1) @Offered = s.SurveyId
                FROM Survey.SurveyDetails AS s
                WHERE s.EventId = @EventId AND s.OrgId = @EventOrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
                ORDER BY s.SurveyId;
            ELSE IF ISNULL(@Kind, 0) <> 1 AND ISNULL(@DefaultOn, 1) = 1
                SELECT TOP (1) @Offered = s.SurveyId
                FROM Survey.SurveyDetails AS s
                WHERE s.IsDefault = 1 AND s.IsDeleted = 0 AND s.EMSEventId IS NULL
                ORDER BY s.SurveyId;

            IF @Offered IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0)
                SET @Offered = NULL;
        END
    END

    IF @ActionId = 1        -- the survey offered for an event
    BEGIN
        IF @Offered IS NOT NULL
           AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                       INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                       WHERE q.SurveyId = @Offered AND a.DonorId = @UserId AND a.EventId = @EventId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
            SET @Offered = NULL;

        SELECT @EventId AS EventId WHERE @EventOrgId IS NOT NULL;

        SELECT s.SurveyId, s.SurveyTitle, @EventId AS EventId, e.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        INNER JOIN Donor.Event AS e ON e.EventId = @EventId
        WHERE s.SurveyId = @Offered;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType, CAST(0 AS bit) AS IsRemoved
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY o.QuestionId, o.SortOrder;
    END
    ELSE IF @ActionId = 2   -- save the answers
    BEGIN
        DECLARE @Given TABLE (QuestionId int NOT NULL PRIMARY KEY, QuestionType int NOT NULL, TextCount int NOT NULL, OptionCount int NOT NULL,
                              AnswerText varchar(100) NULL);
        DECLARE @Saved TABLE (AnswerId int NOT NULL, QuestionId int NOT NULL PRIMARY KEY);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SurveyId = @Offered
                SET @Allowed = @Offered;
            ELSE
                SELECT @Allowed = s.SurveyId
                FROM Survey.SurveyDetails AS s
                INNER JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
                WHERE s.SurveyId = @SurveyId AND s.EventId = @EventId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
                  AND e.IsDeleted = 0 AND e.IsFundRaising = 1
                  AND EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = s.SurveyId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0);

            INSERT INTO @Given (QuestionId, QuestionType, TextCount, OptionCount, AnswerText)
            SELECT a.QuestionId, ISNULL(TRY_CAST(q.QuestionType AS int), 1),
                   SUM(CASE WHEN NULLIF(LTRIM(RTRIM(a.AnswerText)), '') IS NOT NULL THEN 1 ELSE 0 END),
                   SUM(CASE WHEN a.OptionId IS NOT NULL THEN 1 ELSE 0 END),
                   MAX(NULLIF(LTRIM(RTRIM(a.AnswerText)), ''))
            FROM @Answers AS a
            INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId AND q.SurveyId = @Allowed AND ISNULL(q.IsDeleted, 0) = 0
            GROUP BY a.QuestionId, q.QuestionType;

            IF @Allowed IS NULL
               OR NOT EXISTS (SELECT 1 FROM @Answers)
               OR (SELECT COUNT(DISTINCT a.QuestionId) FROM @Answers AS a) <> (SELECT COUNT(*) FROM @Given)
               OR EXISTS (SELECT 1 FROM @Answers AS a WHERE a.OptionId IS NOT NULL
                            AND NOT EXISTS (SELECT 1 FROM Donor.SurveyOption AS o WHERE o.OptionId = a.OptionId AND o.QuestionId = a.QuestionId))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                            INNER JOIN Survey.DonorAnsweredDetails AS a WITH (UPDLOCK, HOLDLOCK) ON a.QuestionId = q.QuestionId
                            WHERE q.SurveyId = @Allowed AND a.DonorId = @UserId AND a.EventId = @EventId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
                SET @Outcome = 7;
            ELSE IF EXISTS (SELECT 1 FROM @Given AS g WHERE g.QuestionType = 2 AND g.OptionCount > 1)
                SET @Outcome = 9;
            ELSE IF EXISTS (SELECT 1 FROM @Given AS g
                            WHERE (g.QuestionType = 1 AND (g.TextCount <> 1 OR g.OptionCount > 0))
                               OR (g.QuestionType IN (2, 3) AND (g.TextCount > 0 OR g.OptionCount = 0)))
                SET @Outcome = 8;
            ELSE
            BEGIN
                INSERT INTO Survey.DonorAnsweredDetails (QuestionId, DonorId, Answer, IsDeleted, EventId, EMSEventId, ParticipantId)
                OUTPUT inserted.AnswerId, inserted.QuestionId INTO @Saved (AnswerId, QuestionId)
                SELECT g.QuestionId, @UserId, CASE WHEN g.QuestionType = 1 THEN g.AnswerText ELSE '' END, 0, @EventId, NULL, NULL
                FROM @Given AS g;

                INSERT INTO Donor.SurveyAnswerOption (AnswerId, OptionId)
                SELECT DISTINCT v.AnswerId, a.OptionId
                FROM @Answers AS a
                INNER JOIN @Saved AS v ON v.QuestionId = a.QuestionId
                WHERE a.OptionId IS NOT NULL;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- my answered surveys (paged)
    BEGIN
        CREATE TABLE #Mine (SurveyId int NOT NULL, EventId int NOT NULL, SurveyTitle varchar(100) NOT NULL, EventName nvarchar(50) NULL,
                            PRIMARY KEY (SurveyId, EventId));

        INSERT INTO #Mine (SurveyId, EventId, SurveyTitle, EventName)
        SELECT DISTINCT s.SurveyId, ISNULL(a.EventId, 0), s.SurveyTitle, e.EventName
        FROM Survey.DonorAnsweredDetails AS a
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId
        LEFT JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE a.DonorId = @UserId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND s.IsDeleted = 0 AND s.EMSEventId IS NULL
          AND (@Search IS NULL OR s.SurveyTitle LIKE @Search + '%')
        OPTION (RECOMPILE);

        SELECT x.SurveyId, x.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM #Mine AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        ORDER BY CASE WHEN @SortBy = 'title' AND @SortDescending = 0 THEN x.SurveyTitle END ASC,
                 CASE WHEN @SortBy = 'title' AND @SortDescending = 1 THEN x.SurveyTitle END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'title' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'title' AND @SortDescending = 1 THEN x.EventName END DESC,
                 x.SurveyId, x.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Mine;
    END
    ELSE IF @ActionId = 4   -- my answers of one survey and event (read only)
    BEGIN
        DECLARE @Mine TABLE (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, Answer varchar(100) NOT NULL);

        INSERT INTO @Mine (AnswerId, QuestionId, Answer)
        SELECT a.AnswerId, a.QuestionId, a.Answer
        FROM Survey.DonorAnsweredDetails AS a
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId
        WHERE a.DonorId = @UserId AND a.EventId = @EventId AND q.SurveyId = @SurveyId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND s.IsDeleted = 0 AND s.EMSEventId IS NULL;

        SELECT s.SurveyId, s.SurveyTitle, @EventId AS EventId, e.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = @EventId
        WHERE s.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine);

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType,
               CAST(ISNULL(q.IsDeleted, 0) AS bit) AS IsRemoved
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine)
          AND (ISNULL(q.IsDeleted, 0) = 0 OR q.QuestionId IN (SELECT m.QuestionId FROM @Mine AS m))
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine)
          AND (ISNULL(q.IsDeleted, 0) = 0 OR q.QuestionId IN (SELECT m.QuestionId FROM @Mine AS m))
        ORDER BY o.QuestionId, o.SortOrder;

        SELECT m.QuestionId, CASE WHEN x.OptionId IS NULL THEN NULLIF(m.Answer, '') END AS AnswerText, x.OptionId
        FROM @Mine AS m
        LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = m.AnswerId
        ORDER BY m.QuestionId, x.OptionId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

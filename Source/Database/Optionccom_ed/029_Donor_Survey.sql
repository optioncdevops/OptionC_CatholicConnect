-- Surveys built in Donor: event surveys and the default survey, the builder, the survey image name, the Survey Details lists and the
-- organisation's Survey Settings (Donor phase 5 slice B, PHASE.md 1.1 "Where surveys live (G1)", "Answers by option id", "Survey kinds",
-- "Event picker (G4)", "Builder limits", "Survey image", "Editing (G6)", "Delete survey (G6)", Q1; items D-B.13, D-B.14, D-B.15, D-B.18).
-- Legacy re-specified (read with OBJECT_DEFINITION and the page scripts, analysis Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md
-- 1.3 to 1.6, 1.9, 1.11): Donor.GetSurveyDetails (list and Default Survey tab), Donor.FetchAdminSurvey 0 (editor and picker),
-- Donor.SaveSurveyDetails, Donor.DeleteSurveyQuestion, the inline check-exist-survey and delete-survey-details, Donor.Savesurveysetting.
-- Not carried over (defects 1, 2, 5, 6, 10 to 15): ids and the organisation from the browser; the title concatenated into SQL; state changes by
-- GET; the hard delete without an organisation or answered check (orphan questions); the question deleted before Save; the dead removed-questions
-- loop and the pipe-joined parameters; no transaction; the picker that used the codes of the wrong status lookup, offered deleted events and hid
-- events used by another organisation's survey; the default editor that merged every default survey; the settings row written on page load.
-- Kept from the legacy: the tables of the Survey schema and their rows (no column added or changed; EMS rows, EMSEventId or ParticipantId set,
-- are never read or written by a procedure below); a changed answered question becomes a new question and the old one is soft-deleted, so its
-- answers keep their meaning; a removed answered question is soft-deleted, an unanswered one is deleted; one live survey per event; a title
-- unique among the organisation's live surveys; the default survey is OrgId 0 / EventId 0; StatusId 0 (Draft is dropped); the settings meaning
-- 1 = enabled.
--
-- Data (2026-11-18): 14 live Donor surveys (13 event surveys, 1 default survey: SurveyId 2), 34 Donor questions (25 live), 15 Donor answers
-- (12 to choice questions, all single positions); Survey.SurveySetting 1 row (organisation 8931), no organisation twice.
--
-- Objects:
--   Donor.SurveyOption (OptionId int IDENTITY PK, QuestionId FK Survey.QuestionDetails, SortOrder tinyint CHECK 1 to 4, OptionText nvarchar(100);
--       UX_SurveyOption_QuestionId_SortOrder): the options of a choice question, in order.
--   Donor.SurveyAnswerOption (AnswerId FK Survey.DonorAnsweredDetails, OptionId FK Donor.SurveyOption; PK (AnswerId, OptionId);
--       IX_SurveyAnswerOption_OptionId): the options a choice answer chose.
--   One-time, guarded steps (each touches only rows that have no option row yet, so a re-run changes nothing):
--       the options of every Donor (non-EMS) choice question (QuestionType 2 or 3), split from the legacy QuestionOptions text ('$'-joined)
--       with their position (OPENJSON keys, compatibility level 130); the legacy Donor choice answers ('$'-joined 1-based positions) converted
--       to option rows. The legacy text columns stay as they are; new rows write '' into QuestionOptions and into Answer of a choice answer.
--   Indexes on the reused tables (rows unchanged; none filtered, because the legacy EMS writers run without QUOTED_IDENTIFIER):
--       IX_SurveyDetails_OrgId_IsDeleted (OrgId, IsDeleted, IsDefault) INCLUDE (EventId, SurveyTitle, EMSEventId, ImageName);
--       IX_SurveyDetails_EventId (EventId) INCLUDE (OrgId, IsDeleted, IsDefault, EMSEventId);
--       IX_QuestionDetails_SurveyId (SurveyId, IsDeleted, SortOrder);
--       IX_DonorAnsweredDetails_QuestionId_EventId (QuestionId, EventId) INCLUDE (DonorId, IsDeleted, EMSEventId, ParticipantId);
--       IX_DonorAnsweredDetails_DonorId_EventId (DonorId, EventId) INCLUDE (QuestionId);
--       UX_SurveySetting_OrgId (created only when no organisation has two rows).
--   Table types: Donor.SurveyQuestionList (RowNo, QuestionId (0 = new), QuestionText varchar(200), QuestionType, SortOrder),
--       Donor.SurveyOptionList (RowNo of the question, SortOrder 1 to 4, OptionText nvarchar(100)).
--   Donor.usp_Survey_Manage (@UserId, @OrgId and @RoleId of the token; a survey is the caller's when it is a live, non-EMS survey and either an
--       event survey of @OrgId for an Admin (@RoleId 2) or the default survey for the SuperAdmin (@RoleId 1)), @ActionId ascending, no gaps:
--       1 = create (DefaultNumber.One; @SurveyTitle, @EventId (Admin), @Questions, @Options): an Admin's event must be a fund-raising,
--           not-deleted event of @OrgId with stored status 2 Active or 3 Completed (outcome 2 otherwise), without a live survey (outcome 4), and
--           the title must be free among the organisation's live surveys (outcome 3); the SuperAdmin creates the default survey only when none
--           exists (outcome 5); any other role outcome 2. One transaction. Answer: Outcome, SurveyId.
--       2 = update (DefaultNumber.Two; @SurveyId, @SurveyTitle, @Questions, @Options): outcome 2 when the survey or a question id is not the
--           caller's; 3 when the title is used by another live survey of the organisation; else, in one transaction, the title (the event never
--           changes), and per question: removed -> soft-deleted when answered, else deleted with its options; changed (text, type or options,
--           compared case-sensitively) and answered -> the old one soft-deleted and a new one inserted; changed and unanswered -> updated in
--           place and its options replaced; unchanged -> its sort order; new -> inserted with its options. Answer: Outcome.
--       3 = delete (DefaultNumber.Three; Admin; @SurveyId): outcome 2 when not the caller's, 6 when any of its questions has an answer; else
--           IsDeleted = 1. Answer: Outcome.
--       4 = get by id (DefaultNumber.Four; @SurveyId): result set 1 the header (no row when not the caller's), 2 the live questions with
--           HasAnswers, 3 their options.
--       5 = list (DefaultNumber.Five; Admin; paged): the organisation's live event surveys; search = title prefix; sort title (default), event,
--           created; QuestionCount (live questions), AnsweredCount (respondents: distinct donor and event), CanDelete; result set 2 TotalCount.
--       6 = event picker (DefaultNumber.Six; Admin): the rule of 1 (EventId, EventName), by name. Bounded.
--       7 = the default survey id (DefaultNumber.Seven; SuperAdmin): SurveyId, 0 when none exists.
--       8 = Default Survey tab (DefaultNumber.Eight; Admin; paged): the organisation's events with answers to the default survey (SurveyId,
--           SurveyTitle, EventId, EventName, HasImage, RespondentCount); search = event name prefix; sort event; result set 2 TotalCount.
--       9 = set the image name (DefaultNumber.Nine; @SurveyId, @Image): outcome 2 when not the caller's; else stores the server-generated name.
--           Answer: Outcome, PreviousFileName (the service deletes that file).
--       10 = the image name for a read (DefaultNumber.Ten; @SurveyId; any role): FileName of a live, non-EMS survey when the caller may see it:
--           an Admin his organisation's event survey or the default survey; the SuperAdmin the default survey; a Donor the default survey, an
--           event survey of an event he can see (phase-4 rule), a survey he answered, or a survey shared with him. Else no row.
--       Any other @ActionId is raised with THROW 50001.
--   Donor.usp_SurveySetting_Manage (Admin; @OrgId of the token), @ActionId ascending, no gaps:
--       1 = get (DefaultNumber.One): IsDefaultEnabled, IsEventEnabled of the organisation's row (1 = enabled); no row = both enabled; nothing
--           is written.
--       2 = save (DefaultNumber.Two; @IsDefaultEnabled, @IsEventEnabled; exactly one enabled, checked by the validator): updates the row or
--           inserts it (read under UPDLOCK, HOLDLOCK). Answer: Outcome (2 without an organisation).
--       Any other @ActionId is raised with THROW 50001.
--   Menu: Admin 224 'Survey Settings' /survey-settings (sliders-horizontal), child of 208 Settings (MERGE on RoleId, Menu_Id, as 003 and 008).
--   Outcome codes (the Application enum SurveyOutcome, shared by 029 to 032): 1 done, 2 not found, 3 title exists, 4 event has a survey,
--       5 default exists, 6 has answers, 7 already answered, 8 answers do not match the questions, 9 more than one option on a single choice.
-- Indexes relied on: the ones above, IX_Event_OrgId_IsDeleted_StartDate (013), UX_EventFundRaisingStatus_OrgId_EventId (024), the primary keys.
-- Plan check (2026-11-18, SET STATISTICS IO ON, real data): see the phase 5 LOG.md. The 100,000-row seed of rule 0.28 is waived by the owner.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event), 024 (Donor.EventFundRaisingStatus index). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'Donor.SurveyOption', N'U') IS NULL
    CREATE TABLE Donor.SurveyOption
    (
        OptionId   int           IDENTITY(1, 1) NOT NULL CONSTRAINT PK_SurveyOption PRIMARY KEY CLUSTERED,
        QuestionId int           NOT NULL CONSTRAINT FK_SurveyOption_QuestionDetails REFERENCES Survey.QuestionDetails (QuestionId),
        SortOrder  tinyint       NOT NULL CONSTRAINT CK_SurveyOption_SortOrder CHECK (SortOrder BETWEEN 1 AND 4),
        OptionText nvarchar(100) NOT NULL
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SurveyOption_QuestionId_SortOrder' AND object_id = OBJECT_ID(N'Donor.SurveyOption'))
    CREATE UNIQUE INDEX UX_SurveyOption_QuestionId_SortOrder ON Donor.SurveyOption (QuestionId, SortOrder) INCLUDE (OptionText);
GO

IF OBJECT_ID(N'Donor.SurveyAnswerOption', N'U') IS NULL
    CREATE TABLE Donor.SurveyAnswerOption
    (
        AnswerId int NOT NULL CONSTRAINT FK_SurveyAnswerOption_DonorAnsweredDetails REFERENCES Survey.DonorAnsweredDetails (AnswerId),
        OptionId int NOT NULL CONSTRAINT FK_SurveyAnswerOption_SurveyOption REFERENCES Donor.SurveyOption (OptionId),
        CONSTRAINT PK_SurveyAnswerOption PRIMARY KEY CLUSTERED (AnswerId, OptionId)
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurveyAnswerOption_OptionId' AND object_id = OBJECT_ID(N'Donor.SurveyAnswerOption'))
    CREATE INDEX IX_SurveyAnswerOption_OptionId ON Donor.SurveyAnswerOption (OptionId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurveyDetails_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Survey.SurveyDetails'))
    CREATE INDEX IX_SurveyDetails_OrgId_IsDeleted ON Survey.SurveyDetails (OrgId, IsDeleted, IsDefault) INCLUDE (EventId, SurveyTitle, EMSEventId, ImageName);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurveyDetails_EventId' AND object_id = OBJECT_ID(N'Survey.SurveyDetails'))
    CREATE INDEX IX_SurveyDetails_EventId ON Survey.SurveyDetails (EventId) INCLUDE (OrgId, IsDeleted, IsDefault, EMSEventId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionDetails_SurveyId' AND object_id = OBJECT_ID(N'Survey.QuestionDetails'))
    CREATE INDEX IX_QuestionDetails_SurveyId ON Survey.QuestionDetails (SurveyId, IsDeleted, SortOrder);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonorAnsweredDetails_QuestionId_EventId' AND object_id = OBJECT_ID(N'Survey.DonorAnsweredDetails'))
    CREATE INDEX IX_DonorAnsweredDetails_QuestionId_EventId ON Survey.DonorAnsweredDetails (QuestionId, EventId) INCLUDE (DonorId, IsDeleted, EMSEventId, ParticipantId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonorAnsweredDetails_DonorId_EventId' AND object_id = OBJECT_ID(N'Survey.DonorAnsweredDetails'))
    CREATE INDEX IX_DonorAnsweredDetails_DonorId_EventId ON Survey.DonorAnsweredDetails (DonorId, EventId) INCLUDE (QuestionId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SurveySetting_OrgId' AND object_id = OBJECT_ID(N'Survey.SurveySetting'))
   AND NOT EXISTS (SELECT 1 FROM Survey.SurveySetting GROUP BY OrgId HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_SurveySetting_OrgId ON Survey.SurveySetting (OrgId) INCLUDE (Isdefault, Isevent, Isdeleted);
GO

-- One-time: the options of the legacy Donor choice questions, with their 1-based position.
INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
SELECT q.QuestionId, CAST(j.[key] AS int) + 1, LTRIM(RTRIM(j.value))
FROM Survey.QuestionDetails AS q
INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId AND s.EMSEventId IS NULL
CROSS APPLY OPENJSON(N'["' + REPLACE(STRING_ESCAPE(q.QuestionOptions, 'json'), N'$', N'","') + N'"]') AS j
WHERE q.QuestionType IN ('2', '3') AND LTRIM(RTRIM(ISNULL(q.QuestionOptions, N''))) <> N''
  AND CAST(j.[key] AS int) < 4 AND LTRIM(RTRIM(j.value)) <> N''
  AND NOT EXISTS (SELECT 1 FROM Donor.SurveyOption AS o WHERE o.QuestionId = q.QuestionId);
GO

-- One-time: the legacy Donor choice answers ('$'-joined positions) as option rows.
INSERT INTO Donor.SurveyAnswerOption (AnswerId, OptionId)
SELECT DISTINCT a.AnswerId, o.OptionId
FROM Survey.DonorAnsweredDetails AS a
INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId AND q.QuestionType IN ('2', '3')
INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId AND s.EMSEventId IS NULL
CROSS APPLY STRING_SPLIT(a.Answer, '$') AS p
INNER JOIN Donor.SurveyOption AS o ON o.QuestionId = a.QuestionId AND o.SortOrder = TRY_CAST(LTRIM(RTRIM(p.value)) AS int)
WHERE a.EMSEventId IS NULL AND a.ParticipantId IS NULL AND a.Answer <> ''
  AND NOT EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS x WHERE x.AnswerId = a.AnswerId);
GO

IF TYPE_ID(N'Donor.SurveyQuestionList') IS NULL
    CREATE TYPE Donor.SurveyQuestionList AS TABLE
    (
        RowNo        int          NOT NULL PRIMARY KEY,
        QuestionId   int          NOT NULL,
        QuestionText varchar(200) NOT NULL,
        QuestionType tinyint      NOT NULL,
        SortOrder    int          NOT NULL
    );
GO

IF TYPE_ID(N'Donor.SurveyOptionList') IS NULL
    CREATE TYPE Donor.SurveyOptionList AS TABLE
    (
        RowNo      int           NOT NULL,
        SortOrder  tinyint       NOT NULL,
        OptionText nvarchar(100) NOT NULL,
        PRIMARY KEY (RowNo, SortOrder)
    );
GO

MERGE Donor.Menu_List WITH (HOLDLOCK) AS target
USING (VALUES
    (2, 224, 208, 'Survey Settings', '/survey-settings', 'sliders-horizontal')
) AS source (RoleId, Menu_Id, M_P_Id, Menu_Name, Routing, Icons)
ON target.RoleId = source.RoleId AND target.Menu_Id = source.Menu_Id
WHEN MATCHED AND (target.M_P_Id <> source.M_P_Id OR target.Menu_Name <> source.Menu_Name OR target.Routing <> source.Routing
                  OR ISNULL(target.Icons, '') <> source.Icons OR target.IsDeleted <> 0 OR target.Live_Flag <> 1 OR target.Staging_Flag <> 1) THEN
    UPDATE SET target.M_P_Id = source.M_P_Id, target.Menu_Name = source.Menu_Name, target.Routing = source.Routing, target.Icons = source.Icons,
               target.IsDeleted = 0, target.Live_Flag = 1, target.Staging_Flag = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Menu_Id, M_P_Id, RoleId, Menu_Name, Routing, Live_Flag, Staging_Flag, IsDeleted, Icons)
    VALUES (source.Menu_Id, source.M_P_Id, source.RoleId, source.Menu_Name, source.Routing, 1, 1, 0, source.Icons);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Survey_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @SurveyTitle    varchar(100)  = NULL,
    @Questions      Donor.SurveyQuestionList READONLY,
    @Options        Donor.SurveyOptionList READONLY,
    @Image          varchar(100)  = NULL,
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
    DECLARE @Outcome int = 1, @Found int, @FoundOrg int, @IsDefault bit, @NewId int = 0, @Previous varchar(100), @DefaultId int;
    DECLARE @Role int = ISNULL(@RoleId, 0);

    SELECT TOP (1) @DefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
    ORDER BY s.SurveyId;

    -- the caller's survey (2, 3, 4, 9): an Admin's live event survey of his organisation, or the default survey of the SuperAdmin
    IF @ActionId IN (2, 3, 4, 9)
        SELECT @Found = s.SurveyId, @FoundOrg = s.OrgId, @IsDefault = ISNULL(s.IsDefault, 0)
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
          AND ((@Role = 2 AND ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0)
               OR (@Role = 1 AND s.SurveyId = @DefaultId));

    IF @ActionId IN (1, 2)
    BEGIN
        CREATE TABLE #Map (RowNo int NOT NULL PRIMARY KEY, QuestionId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                IF @Role = 2
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                   WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND @OrgId > 0 AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId IN (2, 3))
                        SET @Outcome = 2;
                    ELSE IF EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.EventId = @EventId AND s.OrgId = @OrgId AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 4;
                    ELSE IF EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.OrgId = @OrgId AND s.SurveyTitle = LTRIM(RTRIM(@SurveyTitle)) AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 3;
                END
                ELSE IF @Role = 1
                BEGIN
                    IF @DefaultId IS NOT NULL OR EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 5;
                END
                ELSE
                    SET @Outcome = 2;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO Survey.SurveyDetails (OrgId, SurveyTitle, ImageName, CreatedBy, CreatedOn, StatusId, IsDeleted, EventId, IsDefault, EMSEventId)
                    VALUES (CASE WHEN @Role = 2 THEN @OrgId ELSE 0 END, LTRIM(RTRIM(@SurveyTitle)), NULL, @UserId, GETDATE(), 0, 0,
                            CASE WHEN @Role = 2 THEN @EventId ELSE 0 END, CASE WHEN @Role = 1 THEN 1 ELSE 0 END, NULL);
                    SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                    MERGE Survey.QuestionDetails AS target
                    USING (SELECT i.RowNo, i.QuestionText, i.QuestionType, i.SortOrder FROM @Questions AS i) AS source
                    ON 1 = 0
                    WHEN NOT MATCHED THEN
                        INSERT (SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder)
                        VALUES (@NewId, LTRIM(RTRIM(source.QuestionText)), CAST(source.QuestionType AS varchar(3)), N'', 0, source.SortOrder)
                    OUTPUT source.RowNo, inserted.QuestionId INTO #Map (RowNo, QuestionId);

                    INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
                    SELECT m.QuestionId, o.SortOrder, LTRIM(RTRIM(o.OptionText))
                    FROM @Options AS o
                    INNER JOIN #Map AS m ON m.RowNo = o.RowNo
                    INNER JOIN @Questions AS i ON i.RowNo = o.RowNo AND i.QuestionType IN (2, 3);
                END
            END
            ELSE   -- update
            BEGIN
                DECLARE @Live TABLE (QuestionId int NOT NULL PRIMARY KEY, HasAnswers bit NOT NULL, RowNo int NULL, IsChanged bit NOT NULL DEFAULT 0);

                INSERT INTO @Live (QuestionId, HasAnswers)
                SELECT q.QuestionId, CASE WHEN EXISTS (SELECT 1 FROM Survey.DonorAnsweredDetails AS a WHERE a.QuestionId = q.QuestionId) THEN 1 ELSE 0 END
                FROM Survey.QuestionDetails AS q WITH (UPDLOCK, HOLDLOCK)
                WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0;

                IF @Found IS NULL
                   OR EXISTS (SELECT 1 FROM @Questions AS i WHERE i.QuestionId > 0 AND NOT EXISTS (SELECT 1 FROM @Live AS l WHERE l.QuestionId = i.QuestionId))
                    SET @Outcome = 2;
                ELSE IF @IsDefault = 0
                        AND EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.OrgId = @FoundOrg AND s.SurveyId <> @Found AND s.SurveyTitle = LTRIM(RTRIM(@SurveyTitle))
                                      AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                    SET @Outcome = 3;
                ELSE
                BEGIN
                    UPDATE Survey.SurveyDetails SET SurveyTitle = LTRIM(RTRIM(@SurveyTitle)) WHERE SurveyId = @Found;

                    UPDATE l
                    SET l.RowNo = i.RowNo,
                        l.IsChanged = CASE WHEN ISNULL(q.Question, '') COLLATE Latin1_General_CS_AS <> LTRIM(RTRIM(i.QuestionText)) COLLATE Latin1_General_CS_AS
                                             OR ISNULL(q.QuestionType, '') <> CAST(i.QuestionType AS varchar(3))
                                             OR EXISTS (SELECT o.SortOrder, o.OptionText COLLATE Latin1_General_CS_AS FROM Donor.SurveyOption AS o WHERE o.QuestionId = l.QuestionId
                                                        EXCEPT
                                                        SELECT n.SortOrder, LTRIM(RTRIM(n.OptionText)) COLLATE Latin1_General_CS_AS FROM @Options AS n WHERE n.RowNo = i.RowNo AND i.QuestionType IN (2, 3))
                                             OR EXISTS (SELECT n.SortOrder, LTRIM(RTRIM(n.OptionText)) COLLATE Latin1_General_CS_AS FROM @Options AS n WHERE n.RowNo = i.RowNo AND i.QuestionType IN (2, 3)
                                                        EXCEPT
                                                        SELECT o.SortOrder, o.OptionText COLLATE Latin1_General_CS_AS FROM Donor.SurveyOption AS o WHERE o.QuestionId = l.QuestionId)
                                           THEN 1 ELSE 0 END
                    FROM @Live AS l
                    INNER JOIN @Questions AS i ON i.QuestionId = l.QuestionId
                    INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = l.QuestionId;

                    -- removed or changed answered questions are kept, soft-deleted, for their answers
                    UPDATE q SET q.IsDeleted = 1
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    WHERE l.HasAnswers = 1 AND (l.RowNo IS NULL OR l.IsChanged = 1);

                    -- removed unanswered questions are deleted with their options
                    DELETE o FROM Donor.SurveyOption AS o INNER JOIN @Live AS l ON l.QuestionId = o.QuestionId WHERE l.HasAnswers = 0 AND (l.RowNo IS NULL OR l.IsChanged = 1);
                    DELETE q FROM Survey.QuestionDetails AS q INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId WHERE l.HasAnswers = 0 AND l.RowNo IS NULL;

                    -- changed unanswered questions are updated in place (their options were deleted above and are inserted again below)
                    UPDATE q SET q.Question = LTRIM(RTRIM(i.QuestionText)), q.QuestionType = CAST(i.QuestionType AS varchar(3)), q.SortOrder = i.SortOrder
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    INNER JOIN @Questions AS i ON i.RowNo = l.RowNo
                    WHERE l.HasAnswers = 0 AND l.IsChanged = 1;

                    INSERT INTO #Map (RowNo, QuestionId)
                    SELECT l.RowNo, l.QuestionId FROM @Live AS l WHERE l.HasAnswers = 0 AND l.IsChanged = 1;

                    -- unchanged questions keep their row and options; only the order follows the editor
                    UPDATE q SET q.SortOrder = i.SortOrder
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    INNER JOIN @Questions AS i ON i.RowNo = l.RowNo
                    WHERE l.IsChanged = 0;

                    -- new questions and the new versions of changed answered questions
                    MERGE Survey.QuestionDetails AS target
                    USING (SELECT i.RowNo, i.QuestionText, i.QuestionType, i.SortOrder
                           FROM @Questions AS i
                           WHERE i.QuestionId = 0 OR EXISTS (SELECT 1 FROM @Live AS l WHERE l.RowNo = i.RowNo AND l.HasAnswers = 1 AND l.IsChanged = 1)) AS source
                    ON 1 = 0
                    WHEN NOT MATCHED THEN
                        INSERT (SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder)
                        VALUES (@Found, LTRIM(RTRIM(source.QuestionText)), CAST(source.QuestionType AS varchar(3)), N'', 0, source.SortOrder)
                    OUTPUT source.RowNo, inserted.QuestionId INTO #Map (RowNo, QuestionId);

                    INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
                    SELECT m.QuestionId, o.SortOrder, LTRIM(RTRIM(o.OptionText))
                    FROM @Options AS o
                    INNER JOIN #Map AS m ON m.RowNo = o.RowNo
                    INNER JOIN @Questions AS i ON i.RowNo = o.RowNo AND i.QuestionType IN (2, 3);
                END
            END

            COMMIT TRANSACTION;
            IF @ActionId = 1
                SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @NewId ELSE 0 END AS SurveyId;
            ELSE
                SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft), refused when answered
    BEGIN
        IF @Found IS NULL OR @Role <> 2
            SET @Outcome = 2;
        ELSE IF EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId WHERE q.SurveyId = @Found)
            SET @Outcome = 6;
        ELSE
            UPDATE Survey.SurveyDetails SET IsDeleted = 1 WHERE SurveyId = @Found;

        SELECT @Outcome AS Outcome;
    END
    ELSE IF @ActionId = 4   -- get by id: header, questions, options
    BEGIN
        SELECT s.SurveyId, s.SurveyTitle, ISNULL(s.EventId, 0) AS EventId, e.EventName, CAST(ISNULL(s.IsDefault, 0) AS bit) AS IsDefault,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        WHERE s.SurveyId = @Found;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType, q.SortOrder,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Survey.DonorAnsweredDetails AS a WHERE a.QuestionId = q.QuestionId) THEN 1 ELSE 0 END AS bit) AS HasAnswers
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText, o.SortOrder
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY o.QuestionId, o.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list of the organisation's event surveys (paged)
    BEGIN
        CREATE TABLE #Surveys (SurveyId int NOT NULL PRIMARY KEY, SurveyTitle varchar(100) NOT NULL, EventId int NOT NULL, EventName nvarchar(50) NULL,
                               CreatedOn datetime NULL);

        INSERT INTO #Surveys (SurveyId, SurveyTitle, EventId, EventName, CreatedOn)
        SELECT s.SurveyId, s.SurveyTitle, ISNULL(s.EventId, 0), e.EventName, s.CreatedOn
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        WHERE s.OrgId = @OrgId AND @OrgId > 0 AND @Role = 2 AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
          AND (@Search IS NULL OR s.SurveyTitle LIKE @Search + '%')
        OPTION (RECOMPILE);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SurveyId int NOT NULL);

        INSERT INTO #Page (SurveyId)
        SELECT x.SurveyId
        FROM #Surveys AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN x.CreatedOn END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN x.CreatedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'created') AND @SortDescending = 0 THEN x.SurveyTitle END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'created') AND @SortDescending = 1 THEN x.SurveyTitle END DESC,
                 x.SurveyId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.SurveyId, x.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               ISNULL(qc.QuestionCount, 0) AS QuestionCount, ISNULL(ac.AnsweredCount, 0) AS AnsweredCount,
               CAST(CASE WHEN ISNULL(ac.AnsweredCount, 0) = 0 THEN 1 ELSE 0 END AS bit) AS CanDelete
        FROM #Page AS p
        INNER JOIN #Surveys AS x ON x.SurveyId = p.SurveyId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        OUTER APPLY (SELECT COUNT(*) AS QuestionCount FROM Survey.QuestionDetails AS q WHERE q.SurveyId = x.SurveyId AND ISNULL(q.IsDeleted, 0) = 0) AS qc
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount
                     FROM (SELECT DISTINCT a.DonorId, a.EventId
                           FROM Survey.QuestionDetails AS q
                           INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                           WHERE q.SurveyId = x.SurveyId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL) AS r) AS ac
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Surveys;
    END
    ELSE IF @ActionId = 6   -- event picker of the builder
        SELECT e.EventId, e.EventName
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND @OrgId > 0 AND @Role = 2 AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId IN (2, 3)
          AND NOT EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s
                          WHERE s.EventId = e.EventId AND s.OrgId = e.OrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL)
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 7   -- the default survey id
        SELECT CASE WHEN @Role = 1 THEN ISNULL(@DefaultId, 0) ELSE 0 END AS SurveyId;
    ELSE IF @ActionId = 8   -- Default Survey tab: the organisation's events with answers to the default survey
    BEGIN
        CREATE TABLE #Answered (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, RespondentCount int NOT NULL);

        INSERT INTO #Answered (EventId, EventName, RespondentCount)
        SELECT e.EventId, e.EventName, COUNT(DISTINCT a.DonorId)
        FROM Survey.QuestionDetails AS q
        INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
        INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE q.SurveyId = @DefaultId AND @Role = 2 AND @OrgId > 0 AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        GROUP BY e.EventId, e.EventName
        OPTION (RECOMPILE);

        SELECT @DefaultId AS SurveyId, s.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage, x.RespondentCount
        FROM #Answered AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = @DefaultId
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.EventName END DESC,
                 x.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Answered;
    END
    ELSE IF @ActionId = 9   -- set the image name
    BEGIN
        IF @Found IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(LTRIM(RTRIM(s.ImageName)), '') FROM Survey.SurveyDetails AS s WHERE s.SurveyId = @Found;
            UPDATE Survey.SurveyDetails SET ImageName = @Image WHERE SurveyId = @Found;
        END

        SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 10  -- the image name for a read, by role
    BEGIN
        DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

        IF @Role NOT IN (1, 2)
            INSERT INTO @Orgs (OrganizationId)
            SELECT DISTINCT m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
            WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
              AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT NULLIF(LTRIM(RTRIM(s.ImageName)), '') AS FileName
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL AND NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NOT NULL
          AND ((@Role = 2 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0) OR s.SurveyId = @DefaultId))
               OR (@Role = 1 AND s.SurveyId = @DefaultId)
               OR (@Role NOT IN (1, 2)
                   AND (s.SurveyId = @DefaultId
                        OR EXISTS (SELECT 1 FROM Donor.Event AS e INNER JOIN @Orgs AS g ON g.OrganizationId = e.OrgId
                                   WHERE e.EventId = s.EventId AND e.OrgId = s.OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId <> 4)
                        OR EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   WHERE q.SurveyId = s.SurveyId AND a.DonorId = @UserId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
                        OR EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = s.SurveyId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0))));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveySetting_Manage
    @ActionId         int,
    @UserId           int,
    @OrgId            int = NULL,
    @RoleId           int = NULL,
    @IsDefaultEnabled bit = NULL,
    @IsEventEnabled   bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1;

    IF @ActionId = 1        -- get: no row = both enabled; nothing is written
        SELECT CAST(CASE WHEN r.Id IS NULL OR ISNULL(r.Isdefault, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsDefaultEnabled,
               CAST(CASE WHEN r.Id IS NULL OR ISNULL(r.Isevent, 0) = 1 THEN 1 ELSE 0 END AS bit) AS IsEventEnabled
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Survey.SurveySetting AS r ON r.OrgId = @OrgId AND ISNULL(r.Isdeleted, 0) = 0;
    ELSE IF @ActionId = 2   -- save: update or insert the organisation's row
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF ISNULL(@OrgId, 0) <= 0 OR ISNULL(@RoleId, 0) <> 2
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE r SET r.Isdefault = CAST(@IsDefaultEnabled AS int), r.Isevent = CAST(@IsEventEnabled AS int), r.Isdeleted = 0
                FROM Survey.SurveySetting AS r WITH (UPDLOCK, HOLDLOCK)
                WHERE r.OrgId = @OrgId;

                IF @@ROWCOUNT = 0
                    INSERT INTO Survey.SurveySetting (OrgId, Isdefault, Isevent, Isdeleted)
                    VALUES (@OrgId, CAST(@IsDefaultEnabled AS int), CAST(@IsEventEnabled AS int), 0);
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
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

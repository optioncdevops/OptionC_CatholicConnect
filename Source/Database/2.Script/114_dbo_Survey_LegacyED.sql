-- Event phase 9 (Surveys and Feedback), part 1, on the legacy Event/Donor database optionccom_ed (owner decision 2026-11-16): the survey engine common to the Event and
-- Donor services. Run ONLY against optionccom_ed, after 104 to 113 (dbo.Organizations, dbo.UserDetails and dbo.Event of script 107 are used). The text of
-- 102_dbo_Survey.sql (the tables dbo.Survey, dbo.SurveyQuestion, dbo.SurveyOption, dbo.SurveyResponse, dbo.SurveyAnswer and the procedure dbo.usp_Survey_Manage), with only
-- these changes (the procedure name, its parameters, ActionIds and result columns are those of 102, which the Event API (SurveyRepository, EvaluationRepository) already
-- calls, so the C# is unchanged):
--   * the tenant column ParishId is OrgId (as in 105, 107, 113): dbo.Survey.OrgId has a foreign key to the legacy dbo.Organizations (OrganizationId) instead of dbo.Parish;
--     the index names say OrgId (IX_Survey_OrgId_Audience, IX_Survey_OrgId_Audience_Title). The procedure keeps its parameter @ParishId, which carries the organisation id,
--     so the Event API is unchanged. "The events of the parish" are the rows of dbo.Event with OrgId = @ParishId and IsDeleted = 0 (script 107).
--   * the staff respondent (RespondentType 3, the staff evaluation) is a legacy account of the organisation: dbo.UserDetails (UserId, OrgId, IsDeleted 0 or NULL; the legacy
--     table has no Id column and no ParishId): the existence check of ActionId 8 and the name / e-mail read of the response use UserId and OrgId. RespondentId is the
--     UserId. The name is stored on the response when it is saved, so the results need no join to a user table.
--   * DEFAULT SURVEYS (decision P9-2: a survey without an event is offered for every event of its owner) are default surveys of the ORGANISATION: dbo.Survey.EventId NULL with
--     the OrgId of the organisation; the Event API passes the organisation id in @ParishId, so a default survey is offered to the events of that organisation only and no
--     survey of another organisation is ever read ("not found", 0). There is no cross-organisation default survey and no OrgId 0 row.
--   * the compatibility level guard of 110 / 113 (the procedure uses OPENJSON; optionccom_ed is at 130 after 110).
--   Nothing else differs: the rules, limits, result codes and queries of 102 are unchanged (including the plan-check fixes of 102: the page of ActionIds 5 and 12 is cut first).
-- Legacy objects found on optionccom_ed that overlap (read-only look at sys.tables / sys.columns / sys.objects, 2026-11-16) and are NOT touched, copied or altered (owner
-- decision EV13: the new dbo.Survey* tables start empty, no legacy data is copied): Event.FeedBackQuestion (3 rows) and Event.FeedBackAnswer (21) (the legacy event feedback),
-- EMS.CustomQuestions (515), EMS.CustomQuestionsHeader (73), EMS.PredefinedQuestions (7), EMS.RegistrationQuestions (22), the legacy procedures EMS.SaveEventSurveyDetails,
-- EMS.FetchEventSurvey, EMS.GetEventSurveyResult, EMS.SaveParticipantSurvey and EMS.EventFeedBack, the whole legacy [Survey] schema of the Donor application
-- (Survey.SurveyDetails 65, Survey.QuestionDetails 184, Survey.DonorAnsweredDetails 94, Survey.SurveySetting 1, Survey.DefaultSurveyQuestionDetails 0, ...), the [Donor] survey
-- tables and procedures (Donor.DonorSurvey, Donor.SurveyResult, Donor.Feedback, Donor.SaveSurveyDetails, ...) and the Volunteer feedback / evaluation tables. The new
-- dbo.Survey, dbo.SurveyQuestion, dbo.SurveyOption, dbo.SurveyResponse and dbo.SurveyAnswer are SEPARATE from all of them (none of those names existed in dbo, and no
-- procedure dbo.usp_Survey_Manage existed). The Donor service may reuse this engine later (decision EV, shared engine): its respondents are RespondentType 2.
-- ---- the design of 102 (text unchanged except for the changes above) ----
-- The engine does not read a table of a service schema: the caller passes the organisation, the event and the respondent (RespondentType 1 Participant, 2 Donor, 3 Staff
-- user, with the id of that identity). For a staff respondent (type 3) the procedure reads the name and e-mail from dbo.UserDetails itself (a dbo table).
-- The organisation and the user are ALWAYS @ParishId / @UserId from the token of the calling service; a survey or an event of another organisation is "not found" (0), never data.
-- Audience: 1 Participants (Event), 2 Donors (Donor), 3 Staff evaluation (Event). Status: 1 Draft, 2 Published, 3 Closed. QuestionType: 1 Text, 2 Single Choice, 3 Multiple
-- Choice. Decisions P9-1 to P9-14 of .claude/phases/Event/phase-9-surveys-and-feedback/PHASE.md.
-- Result codes (a Result column): > 0 the new id, 1 done, 0 not found, -1 another live survey of the organisation and audience has this title (any letter case), or the
-- respondent already answered (audiences 1 and 2), -2 a reference is not valid (the event is not of the organisation, a question or option id is not of the survey, an
-- option is not of its question, a single-choice question with more than one option, a text question with options or a choice question with a text, a question
-- structure out of its limits), -8 the organisation already has 200 live surveys of the audience, -28 the survey has responses and its questions, options, event or
-- audience would change, -29 a required question is not answered, -30 the survey is not Published (or not of the respondent's audience).
-- dbo.usp_Survey_Manage @ActionId, in ascending order with no gaps (DefaultNumber in the repository):
--   1 = insert survey (One)        @Questions = JSON array [{ Id, Text, QuestionType, IsRequired, Options: [{ Id, Text }] }] (PascalCase, the order of the array is the order
--                                  shown); Result = the new id, or -1 / -2 / -8
--   2 = update survey (Two)        merges the questions and options by id (missing ones are removed, Id 0 is new); Result 1, or 0 / -1 / -2 / -28
--   3 = delete survey (Three)      soft delete (IsDeleted); the responses stay; Result 1 or 0
--   4 = by id (Four)               four result sets: the survey (no row when @Id = 0 or not of the organisation), its questions, their options, the events of the
--                                  organisation for the event picker (Id, Name; at most 500, newest first)
--   5 = list (Five)                two result sets: one page of the surveys of the organisation and @Audience, @EventScope 1 event surveys (optionally of @EventId) or 2 default
--                                  surveys; sort created (default, newest first) / title; prefix search on the title; the total count
--   6 = set status (Six)           @Status; Result 1 or 0
--   7 = set image (Seven)          @FileName (NULL removes it); Result 1 with the previous FileName, or 0
--   8 = save response (Eight)      @Id survey (or NULL: the form of action 9), @EventId, @RespondentType, @RespondentId, @RespondentName, @RespondentEmail, @Answers = JSON array
--                                  [{ QuestionId, OptionIds: [..], AnswerText }]; inserts the response, or replaces the answers of the respondent's response for the staff
--                                  evaluation (audience 3); Result = the response id with IsUpdate, or 0 / -1 / -2 / -29 / -30
--   9 = respondent form (Nine)     five result sets: the survey (with EventName, SubmittedAt of the respondent; no row = no form), its questions, their options, the respondent's
--                                  answers (QuestionId, OptionId, AnswerText); @Id NULL picks the newest Published survey of @Audience for @EventId, else the newest Published
--                                  default survey of the organisation (the evaluation form, P9-10)
--  10 = results (Ten)              three result sets: the header (SurveyId, Title, EventId, ResponseCount), the questions (Id, Text, QuestionType, AnswerCount), the options
--                                  (Id, QuestionId, Text, Count); @EventId NULL counts every event of a default survey
--  11 = text answers (Eleven)      two result sets: one page of the text answers of @QuestionId (AnswerText, SubmittedAt; newest first), the total count
--  12 = respondents (Twelve)       two result sets: one page of the responses (ResponseId, Name, Email, EventName, SubmittedAt; sort submitted (default, newest first) / name),
--                                  the total count
--  13 = evaluations (Thirteen)     two result sets: one page of the events of the organisation with EvaluationCount (staff responses) and MyEvaluationAt (the response of
--                                  @UserId); sort start (default, newest first) / name; prefix search on the event name; the total count
--  14 = image file name (Fourteen) one row: Result 1 with the FileName of the survey image of the organisation, or Result 0 (no image, no such survey); @Id, @ParishId
-- Indexes: IX_Survey_OrgId_Audience (OrgId, Audience, IsDeleted, EventId, CreatedAt, Id) INCLUDE the list columns, IX_Survey_OrgId_Audience_Title (the title search and sort),
-- IX_Survey_EventId, IX_SurveyQuestion_SurveyId_SortOrder, IX_SurveyOption_QuestionId_SortOrder, UX_SurveyResponse_Survey_Event_Respondent (one answer per respondent),
-- IX_SurveyResponse_SurveyId_SubmittedAt INCLUDE the respondent columns (the respondents page), IX_SurveyResponse_EventId_RespondentType (the evaluation counts),
-- IX_SurveyAnswer_QuestionId_OptionId INCLUDE (ResponseId) (the result counts), IX_SurveyAnswer_ResponseId (the respondent's answers).
-- Writes: SET XACT_ABORT ON, one transaction, the survey row locked (UPDLOCK) before the checks; 2601 / 2627 on the response answered -1.
-- Rights: none here; the API checks the page right through Event.usp_ModuleRight_GetAccess (script 104) before it calls this procedure; there is no Event.ModuleRight table.
-- Never run 102 on optionccom_ed, and never run this script on a database built from 001 to 103. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.
-- Dry run (2026-11-16, throw-away LocalDB database CcEdMock9 with stubs of dbo.Organizations, dbo.UserDetails, dbo.Event (with the filtered indexes of 107), Event.Participant,
-- Event.Booking and Event.Attendee, compatibility level 130): 114 and 115 applied twice (exit 0 both times); every ActionId 1 to 14 of dbo.usp_Survey_Manage hand-tested for its
-- success and each result code (1 id, -1 title taken and answered twice, -2 event of another organisation / text with options / option of another question / foreign question id,
-- -8 with 200 surveys inserted directly, -28 structure change after a response, -29, -30 Closed survey, 0 for a survey, event or staff user (other organisation, deleted) not
-- found, the IsUpdate replacement of the staff evaluation) and for the data of another organisation being "not found" (the procedure does its own ROLLBACK, so the tests ran
-- outside an outer transaction and the figures below inside one that held only successful paths and was rolled back).
-- Plan check (2026-11-16, LocalDB, SET STATISTICS IO ON, logical reads; 100,000 default surveys of one organisation and audience, one event survey with 100,000 responses and
-- about 400,000 answers (a text, two single-choice and one multiple-choice question), 100,003 events of one organisation, staff evaluations on 99 of them):
--   ActionId 5 default tab page 1:       Survey 3 reads + the counts of the page by seeks (SurveyQuestion 20, SurveyResponse 40); count: Survey 739 (the 100,000 rows); 9 ms CPU
--                                        for the page; page 5,000: Survey 373 + the same seeks, 31 ms; title prefix search "Survey 0999": Survey 4 + 4 reads, 16 ms;
--                                        title sort page 1: Survey 739 + 739 (a scan of the covering index, 60 to 80 ms; moot in use: the organisation is capped at 200 live
--                                        surveys per audience, -8)
--   ActionId 10 results:                 Survey 3, SurveyResponse 289 (header count), SurveyAnswer 1,323 + 1,017 + SurveyOption 8 (the counts of 400,000 answers); 200 ms CPU.
--                                        Known limit: the counts read every answer of the survey (an aggregate report, not a list)
--   ActionId 11 text answers page 1:     SurveyAnswer 1,085 + SurveyResponse 35; count SurveyAnswer 328; 28 ms
--   ActionId 12 respondents page 1:      SurveyResponse 3 for the page ids, then 30 (page rows) + Event 30; count 289; 13 ms. Page 5,000: SurveyResponse 513 + 30 + Event 30,
--                                        count 289; 21 ms. Name sort page 1: SurveyResponse 2,027 (a sort of the survey's responses), 110 ms
--   ActionId 13 evaluations page 1:      Event 3 reads + SurveyResponse 30 (the counts by seeks on IX_SurveyResponse_EventId_RespondentType); count Event 705; 45 ms. Page 5,000
--                                        (the default start sort): Event 354 + SurveyResponse 30; 28 ms; search "Event 0999" by name: Event 4 + 4 (the page is cut first; in the first
--                                        dry run the dbo.Event stub lacked the WHERE IsDeleted = 0 filter of the indexes of 107 and the page read 705 reads with 1.0 s of CPU; with
--                                        the filtered indexes of 107 as here it is 354 reads)

IF (SELECT compatibility_level FROM sys.databases WHERE database_id = DB_ID()) < 130
BEGIN
    DECLARE @Alter nvarchar(300) = N'ALTER DATABASE ' + QUOTENAME(DB_NAME()) + N' SET COMPATIBILITY_LEVEL = 130';
    EXEC sys.sp_executesql @Alter;
END
GO
IF OBJECT_ID(N'dbo.Survey', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Survey
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        OrgId  int           NOT NULL,
        EventId   int           NULL,
        Audience  tinyint       NOT NULL,
        Title     nvarchar(100) NOT NULL,
        Status    tinyint       NOT NULL CONSTRAINT DF_Survey_Status DEFAULT (1),
        ImageFile nvarchar(260) NULL,
        IsDeleted bit           NOT NULL CONSTRAINT DF_Survey_IsDeleted DEFAULT (0),
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_Survey_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_Survey PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Survey_Organizations FOREIGN KEY (OrgId) REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT FK_Survey_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_Survey_Audience CHECK (Audience BETWEEN 1 AND 3),
        CONSTRAINT CK_Survey_Status CHECK (Status BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Survey') AND name = N'IX_Survey_OrgId_Audience')
    CREATE INDEX IX_Survey_OrgId_Audience ON dbo.Survey (OrgId, Audience, IsDeleted, EventId, CreatedAt, Id) INCLUDE (Title, Status, ImageFile);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Survey') AND name = N'IX_Survey_OrgId_Audience_Title')
    CREATE INDEX IX_Survey_OrgId_Audience_Title ON dbo.Survey (OrgId, Audience, IsDeleted, Title, Id) INCLUDE (EventId, Status, ImageFile, CreatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Survey') AND name = N'IX_Survey_EventId')
    CREATE INDEX IX_Survey_EventId ON dbo.Survey (EventId) WHERE EventId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.SurveyQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurveyQuestion
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        SurveyId     int           NOT NULL,
        Text         nvarchar(200) NOT NULL,
        QuestionType tinyint       NOT NULL,
        IsRequired   bit           NOT NULL CONSTRAINT DF_SurveyQuestion_IsRequired DEFAULT (1),
        SortOrder    int           NOT NULL,
        CONSTRAINT PK_SurveyQuestion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyQuestion_Survey FOREIGN KEY (SurveyId) REFERENCES dbo.Survey (Id),
        CONSTRAINT CK_SurveyQuestion_QuestionType CHECK (QuestionType BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyQuestion') AND name = N'IX_SurveyQuestion_SurveyId_SortOrder')
    CREATE INDEX IX_SurveyQuestion_SurveyId_SortOrder ON dbo.SurveyQuestion (SurveyId, SortOrder, Id) INCLUDE (Text, QuestionType, IsRequired);
GO

IF OBJECT_ID(N'dbo.SurveyOption', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurveyOption
    (
        Id         int           IDENTITY (1, 1) NOT NULL,
        QuestionId int           NOT NULL,
        Text       nvarchar(100) NOT NULL,
        SortOrder  int           NOT NULL,
        CONSTRAINT PK_SurveyOption PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyOption_SurveyQuestion FOREIGN KEY (QuestionId) REFERENCES dbo.SurveyQuestion (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyOption') AND name = N'IX_SurveyOption_QuestionId_SortOrder')
    CREATE INDEX IX_SurveyOption_QuestionId_SortOrder ON dbo.SurveyOption (QuestionId, SortOrder, Id) INCLUDE (Text);
GO

IF OBJECT_ID(N'dbo.SurveyResponse', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurveyResponse
    (
        Id              int           IDENTITY (1, 1) NOT NULL,
        SurveyId        int           NOT NULL,
        EventId         int           NOT NULL,
        RespondentType  tinyint       NOT NULL,
        RespondentId    int           NOT NULL,
        RespondentName  nvarchar(150) NOT NULL,
        RespondentEmail nvarchar(255) NULL,
        SubmittedAt     datetime2(3)  NOT NULL CONSTRAINT DF_SurveyResponse_SubmittedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt       datetime2(3)  NULL,
        CONSTRAINT PK_SurveyResponse PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyResponse_Survey FOREIGN KEY (SurveyId) REFERENCES dbo.Survey (Id),
        CONSTRAINT FK_SurveyResponse_Event FOREIGN KEY (EventId) REFERENCES dbo.Event (Id),
        CONSTRAINT CK_SurveyResponse_RespondentType CHECK (RespondentType BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyResponse') AND name = N'UX_SurveyResponse_Survey_Event_Respondent')
    CREATE UNIQUE INDEX UX_SurveyResponse_Survey_Event_Respondent ON dbo.SurveyResponse (SurveyId, EventId, RespondentType, RespondentId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyResponse') AND name = N'IX_SurveyResponse_SurveyId_SubmittedAt')
    CREATE INDEX IX_SurveyResponse_SurveyId_SubmittedAt ON dbo.SurveyResponse (SurveyId, SubmittedAt DESC, Id DESC) INCLUDE (EventId, RespondentName, RespondentEmail);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyResponse') AND name = N'IX_SurveyResponse_EventId_RespondentType')
    CREATE INDEX IX_SurveyResponse_EventId_RespondentType ON dbo.SurveyResponse (EventId, RespondentType, RespondentId) INCLUDE (SubmittedAt);
GO

IF OBJECT_ID(N'dbo.SurveyAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurveyAnswer
    (
        Id         bigint         IDENTITY (1, 1) NOT NULL,
        ResponseId int            NOT NULL,
        QuestionId int            NOT NULL,
        OptionId   int            NULL,
        AnswerText nvarchar(1000) NULL,
        CONSTRAINT PK_SurveyAnswer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyAnswer_SurveyResponse FOREIGN KEY (ResponseId) REFERENCES dbo.SurveyResponse (Id) ON DELETE CASCADE,
        CONSTRAINT FK_SurveyAnswer_SurveyQuestion FOREIGN KEY (QuestionId) REFERENCES dbo.SurveyQuestion (Id),
        CONSTRAINT FK_SurveyAnswer_SurveyOption FOREIGN KEY (OptionId) REFERENCES dbo.SurveyOption (Id),
        CONSTRAINT CK_SurveyAnswer_OptionOrText CHECK ((OptionId IS NULL AND AnswerText IS NOT NULL) OR (OptionId IS NOT NULL AND AnswerText IS NULL))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyAnswer') AND name = N'IX_SurveyAnswer_QuestionId_OptionId')
    CREATE INDEX IX_SurveyAnswer_QuestionId_OptionId ON dbo.SurveyAnswer (QuestionId, OptionId) INCLUDE (ResponseId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SurveyAnswer') AND name = N'IX_SurveyAnswer_ResponseId')
    CREATE INDEX IX_SurveyAnswer_ResponseId ON dbo.SurveyAnswer (ResponseId) INCLUDE (QuestionId, OptionId);
GO

CREATE OR ALTER PROCEDURE dbo.usp_Survey_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @Id              int            = NULL,
    @EventId         int            = NULL,
    @Audience        tinyint        = NULL,
    @Title           nvarchar(100)  = NULL,
    @Status          tinyint        = NULL,
    @Questions       nvarchar(max)  = NULL,
    @FileName        nvarchar(260)  = NULL,
    @EventScope      tinyint        = NULL,
    @QuestionId      int            = NULL,
    @RespondentType  tinyint        = NULL,
    @RespondentId    int            = NULL,
    @RespondentName  nvarchar(150)  = NULL,
    @RespondentEmail nvarchar(255)  = NULL,
    @Answers         nvarchar(max)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Count int, @Previous nvarchar(260), @CurrentEvent int, @CurrentAudience tinyint, @HasResponses bit = 0,
            @ResponseId int, @IsUpdate bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    -- The question structure of a save (actions 1 and 2): one row per question and option, the array position is the order.
    DECLARE @Q TABLE (QKey int NOT NULL PRIMARY KEY, QId int NULL, Text nvarchar(400) COLLATE DATABASE_DEFAULT NULL, QuestionType tinyint NULL, IsRequired bit NULL);
    DECLARE @NewQ TABLE (QKey int NOT NULL PRIMARY KEY, NewId int NOT NULL);
    DECLARE @O TABLE (QKey int NOT NULL, OKey int NOT NULL, OId int NULL, Text nvarchar(200) COLLATE DATABASE_DEFAULT NULL, PRIMARY KEY (QKey, OKey));
    DECLARE @A TABLE (QuestionId int NOT NULL, OptionId int NULL, AnswerText nvarchar(max) COLLATE DATABASE_DEFAULT NULL);

    SET @Title = LTRIM(RTRIM(@Title));
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId IN (1, 2)  -- insert or update a survey with its questions
    BEGIN
        INSERT INTO @Q (QKey, QId, Text, QuestionType, IsRequired)
        SELECT CAST(q.[key] AS int), NULLIF(j.Id, 0), LTRIM(RTRIM(j.Text)), j.QuestionType, ISNULL(j.IsRequired, 1)
        FROM OPENJSON(@Questions) AS q
        CROSS APPLY OPENJSON(q.value) WITH (Id int '$.Id', Text nvarchar(400) '$.Text', QuestionType tinyint '$.QuestionType', IsRequired bit '$.IsRequired') AS j;

        INSERT INTO @O (QKey, OKey, OId, Text)
        SELECT CAST(q.[key] AS int), CAST(o.[key] AS int), NULLIF(j.Id, 0), LTRIM(RTRIM(j.Text))
        FROM OPENJSON(@Questions) AS q
        CROSS APPLY OPENJSON(q.value, '$.Options') AS o
        CROSS APPLY OPENJSON(o.value) WITH (Id int '$.Id', Text nvarchar(200) '$.Text') AS j;

        BEGIN TRANSACTION;
        BEGIN TRY
            IF @ActionId = 2
            BEGIN
                SELECT @Found = 1, @CurrentEvent = s.EventId, @CurrentAudience = s.Audience
                FROM dbo.Survey AS s WITH (UPDLOCK)
                WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;
                IF @Found = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                    RETURN;
                END

                SET @HasResponses = CASE WHEN EXISTS (SELECT 1 FROM dbo.SurveyResponse WHERE SurveyId = @Id) THEN 1 ELSE 0 END;
            END

            -- The structure: 1 to 50 questions, a text 1 to 200, a type 1 to 3; a text question has no option, a choice question 2 to 20 options of 1 to 100
            -- characters, unique within the question; the event is of the parish; the ids are of this survey and of their question.
            IF NOT EXISTS (SELECT 1 FROM @Q) OR (SELECT COUNT(1) FROM @Q) > 50
               OR EXISTS (SELECT 1 FROM @Q WHERE Text IS NULL OR Text = N'' OR LEN(Text) > 200 OR QuestionType IS NULL OR QuestionType NOT BETWEEN 1 AND 3)
               OR EXISTS (SELECT 1 FROM @O WHERE Text IS NULL OR Text = N'' OR LEN(Text) > 100)
               OR EXISTS (SELECT 1 FROM @Q AS q WHERE q.QuestionType = 1 AND EXISTS (SELECT 1 FROM @O AS o WHERE o.QKey = q.QKey))
               OR EXISTS (SELECT 1 FROM @Q AS q WHERE q.QuestionType IN (2, 3) AND (SELECT COUNT(1) FROM @O AS o WHERE o.QKey = q.QKey) NOT BETWEEN 2 AND 20)
               OR EXISTS (SELECT 1 FROM @O GROUP BY QKey, Text HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @Q GROUP BY QId HAVING QId IS NOT NULL AND COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @O GROUP BY OId HAVING OId IS NOT NULL AND COUNT(1) > 1)
               OR (@EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0))
               OR (@ActionId = 1 AND (EXISTS (SELECT 1 FROM @Q WHERE QId IS NOT NULL) OR EXISTS (SELECT 1 FROM @O WHERE OId IS NOT NULL)))
               OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Q AS q WHERE q.QId IS NOT NULL
                                                   AND NOT EXISTS (SELECT 1 FROM dbo.SurveyQuestion AS sq WHERE sq.Id = q.QId AND sq.SurveyId = @Id)))
               OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @O AS o INNER JOIN @Q AS q ON q.QKey = o.QKey WHERE o.OId IS NOT NULL
                                                   AND NOT EXISTS (SELECT 1 FROM dbo.SurveyOption AS so WHERE so.Id = o.OId AND so.QuestionId = q.QId)))
               OR @Audience IS NULL OR @Audience NOT BETWEEN 1 AND 3 OR @Status IS NULL OR @Status NOT BETWEEN 1 AND 3
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            -- Answered surveys keep their structure (P9-4): the same questions and options (ids, texts, types, required flags, order), the same event and audience.
            IF @HasResponses = 1
               AND (ISNULL(@CurrentEvent, 0) <> ISNULL(@EventId, 0) OR @CurrentAudience <> @Audience
                    OR EXISTS (SELECT QId, Text, QuestionType, IsRequired, QKey + 1 FROM @Q
                               EXCEPT SELECT Id, Text, QuestionType, IsRequired, SortOrder FROM dbo.SurveyQuestion WHERE SurveyId = @Id)
                    OR EXISTS (SELECT Id, Text, QuestionType, IsRequired, SortOrder FROM dbo.SurveyQuestion WHERE SurveyId = @Id
                               EXCEPT SELECT QId, Text, QuestionType, IsRequired, QKey + 1 FROM @Q)
                    OR EXISTS (SELECT o.OId, q.QId, o.Text, o.OKey + 1 FROM @O AS o INNER JOIN @Q AS q ON q.QKey = o.QKey
                               EXCEPT SELECT so.Id, so.QuestionId, so.Text, so.SortOrder FROM dbo.SurveyOption AS so
                                      INNER JOIN dbo.SurveyQuestion AS sq ON sq.Id = so.QuestionId WHERE sq.SurveyId = @Id)
                    OR EXISTS (SELECT so.Id, so.QuestionId, so.Text, so.SortOrder FROM dbo.SurveyOption AS so
                               INNER JOIN dbo.SurveyQuestion AS sq ON sq.Id = so.QuestionId WHERE sq.SurveyId = @Id
                               EXCEPT SELECT o.OId, q.QId, o.Text, o.OKey + 1 FROM @O AS o INNER JOIN @Q AS q ON q.QKey = o.QKey))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Survey WITH (UPDLOCK, HOLDLOCK)
                       WHERE OrgId = @ParishId AND Audience = @Audience AND IsDeleted = 0 AND Title = @Title AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF @ActionId = 1 AND (SELECT COUNT(1) FROM dbo.Survey WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Audience = @Audience AND IsDeleted = 0) >= 200
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO dbo.Survey (OrgId, EventId, Audience, Title, Status, CreatedBy)
                VALUES (@ParishId, @EventId, @Audience, @Title, @Status, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
                SET @NewId = @Id;
            END
            ELSE
            BEGIN
                UPDATE dbo.Survey
                SET EventId = @EventId, Audience = @Audience, Title = @Title, Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;
                SET @NewId = 1;

                -- Removed options and questions (only possible without responses).
                DELETE so
                FROM dbo.SurveyOption AS so
                INNER JOIN dbo.SurveyQuestion AS sq ON sq.Id = so.QuestionId
                WHERE sq.SurveyId = @Id AND NOT EXISTS (SELECT 1 FROM @O AS o WHERE o.OId = so.Id);

                DELETE sq
                FROM dbo.SurveyQuestion AS sq
                WHERE sq.SurveyId = @Id AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.QId = sq.Id);

                UPDATE sq
                SET Text = q.Text, QuestionType = q.QuestionType, IsRequired = q.IsRequired, SortOrder = q.QKey + 1
                FROM dbo.SurveyQuestion AS sq
                INNER JOIN @Q AS q ON q.QId = sq.Id;

                UPDATE so
                SET Text = o.Text, SortOrder = o.OKey + 1
                FROM dbo.SurveyOption AS so
                INNER JOIN @O AS o ON o.OId = so.Id;
            END

            -- New questions keep the link to their array position, so their new options find them.
            MERGE dbo.SurveyQuestion AS target
            USING (SELECT QKey, Text, QuestionType, IsRequired FROM @Q WHERE QId IS NULL) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (SurveyId, Text, QuestionType, IsRequired, SortOrder) VALUES (@Id, source.Text, source.QuestionType, source.IsRequired, source.QKey + 1)
            OUTPUT source.QKey, inserted.Id INTO @NewQ (QKey, NewId);

            INSERT INTO dbo.SurveyOption (QuestionId, Text, SortOrder)
            SELECT ISNULL(q.QId, n.NewId), o.Text, o.OKey + 1
            FROM @O AS o
            INNER JOIN @Q AS q ON q.QKey = o.QKey
            LEFT JOIN @NewQ AS n ON n.QKey = o.QKey
            WHERE o.OId IS NULL;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): the responses and the image file stay
    BEGIN
        UPDATE dbo.Survey SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): survey, questions, options, events of the parish
    BEGIN
        SELECT s.Id, s.Title, s.EventId, e.Name AS EventName, s.Audience, s.Status, CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
               (SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) THEN 1 ELSE 0 END AS bit) AS IsLocked, s.CreatedAt
        FROM dbo.Survey AS s
        LEFT JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;

        SELECT q.Id, q.Text, q.QuestionType, q.IsRequired, q.SortOrder
        FROM dbo.SurveyQuestion AS q
        INNER JOIN dbo.Survey AS s ON s.Id = q.SurveyId
        WHERE q.SurveyId = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0
        ORDER BY q.SortOrder, q.Id;

        SELECT o.Id, o.QuestionId, o.Text, o.SortOrder
        FROM dbo.SurveyOption AS o
        INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId
        INNER JOIN dbo.Survey AS s ON s.Id = q.SurveyId
        WHERE q.SurveyId = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0
        ORDER BY q.SortOrder, o.SortOrder, o.Id;

        SELECT TOP (500) e.Id, e.Name
        FROM dbo.Event AS e
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0
        ORDER BY e.StartsAtUtc DESC, e.Id DESC;
    END
    ELSE IF @ActionId = 5   -- list of one tab: one page first, then its counts (seeks per row of the page), then the total count
    BEGIN
        WITH page AS
        (
            SELECT s.Id, s.Title, s.EventId, e.Name AS EventName, s.Audience, s.Status, s.ImageFile, s.CreatedAt
            FROM dbo.Survey AS s
            LEFT JOIN dbo.Event AS e ON e.Id = s.EventId
            WHERE s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0
              AND ((@EventScope = 1 AND s.EventId IS NOT NULL AND e.IsDeleted = 0 AND (@EventId IS NULL OR s.EventId = @EventId)) OR (@EventScope = 2 AND s.EventId IS NULL))
              AND (@Search IS NULL OR s.Title LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN s.Title END ASC,
                     CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN s.Title END DESC,
                     CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 0 THEN s.CreatedAt END DESC,
                     CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 1 THEN s.CreatedAt END ASC,
                     s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT p.Id, p.Title, p.EventId, p.EventName, p.Audience, p.Status, CAST(CASE WHEN p.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               qc.QuestionCount, rc.ResponseCount, p.CreatedAt
        FROM page AS p
        OUTER APPLY (SELECT COUNT(1) AS QuestionCount FROM dbo.SurveyQuestion AS q WITH (FORCESEEK) WHERE q.SurveyId = p.Id) AS qc
        OUTER APPLY (SELECT COUNT(1) AS ResponseCount FROM dbo.SurveyResponse AS r WITH (FORCESEEK) WHERE r.SurveyId = p.Id) AS rc
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN p.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN p.Title END DESC,
                 CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 0 THEN p.CreatedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 1 THEN p.CreatedAt END ASC,
                 p.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Survey AS s
        LEFT JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0
          AND ((@EventScope = 1 AND s.EventId IS NOT NULL AND e.IsDeleted = 0 AND (@EventId IS NULL OR s.EventId = @EventId)) OR (@EventScope = 2 AND s.EventId IS NULL))
          AND (@Search IS NULL OR s.Title LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set status
    BEGIN
        UPDATE dbo.Survey SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0 AND @Status BETWEEN 1 AND 3;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 7   -- set the image (NULL removes it): returns the previous file
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1, @Previous = ImageFile FROM dbo.Survey WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE dbo.Survey SET ImageFile = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (8, 9)   -- save a response / the respondent's form
    BEGIN
        -- The event of the response is of the parish and not deleted; no survey without it.
        IF NOT EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
            SET @Id = NULL;
        ELSE IF @Id IS NULL
            SELECT TOP (1) @Id = s.Id
            FROM dbo.Survey AS s
            WHERE s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0 AND s.Status = 2 AND (s.EventId = @EventId OR s.EventId IS NULL)
            ORDER BY CASE WHEN s.EventId IS NULL THEN 1 ELSE 0 END, s.Id DESC;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Survey AS s
                            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL))
            SET @Id = NULL;

        IF @RespondentType = 3 AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @RespondentId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            SET @Id = NULL;

        SELECT @ResponseId = r.Id FROM dbo.SurveyResponse AS r
        WHERE r.SurveyId = @Id AND r.EventId = @EventId AND r.RespondentType = @RespondentType AND r.RespondentId = @RespondentId;

        IF @ActionId = 9
        BEGIN
            -- The form is shown while Published, or read only once answered.
            IF NOT EXISTS (SELECT 1 FROM dbo.Survey WHERE Id = @Id AND (Status = 2 OR @ResponseId IS NOT NULL))
                SET @Id = NULL;

            SELECT s.Id, s.Title, s.EventId AS SurveyEventId, @EventId AS EventId, e.Name AS EventName, s.Audience, s.Status,
                   CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
                   (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
                   r.SubmittedAt, r.UpdatedAt, s.CreatedAt
            FROM dbo.Survey AS s
            INNER JOIN dbo.Event AS e ON e.Id = @EventId
            LEFT JOIN dbo.SurveyResponse AS r ON r.Id = @ResponseId
            WHERE s.Id = @Id;

            SELECT q.Id, q.Text, q.QuestionType, q.IsRequired, q.SortOrder FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = @Id ORDER BY q.SortOrder, q.Id;

            SELECT o.Id, o.QuestionId, o.Text, o.SortOrder
            FROM dbo.SurveyOption AS o
            INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId
            WHERE q.SurveyId = @Id
            ORDER BY q.SortOrder, o.SortOrder, o.Id;

            SELECT a.QuestionId, a.OptionId, a.AnswerText FROM dbo.SurveyAnswer AS a WHERE a.ResponseId = @ResponseId AND @Id IS NOT NULL ORDER BY a.Id;
            RETURN;
        END

        -- ActionId 8: save the answers.
        IF @Id IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(0 AS bit) AS IsUpdate;
            RETURN;
        END

        INSERT INTO @A (QuestionId, OptionId, AnswerText)
        SELECT j.QuestionId, CAST(o.value AS int), NULL
        FROM OPENJSON(@Answers) AS a
        CROSS APPLY OPENJSON(a.value) WITH (QuestionId int '$.QuestionId') AS j
        CROSS APPLY OPENJSON(a.value, '$.OptionIds') AS o;

        INSERT INTO @A (QuestionId, OptionId, AnswerText)
        SELECT j.QuestionId, NULL, LTRIM(RTRIM(j.AnswerText))
        FROM OPENJSON(@Answers) AS a
        CROSS APPLY OPENJSON(a.value) WITH (QuestionId int '$.QuestionId', AnswerText nvarchar(max) '$.AnswerText') AS j
        WHERE NULLIF(LTRIM(RTRIM(j.AnswerText)), N'') IS NOT NULL;

        IF @RespondentType = 3
            SELECT @RespondentName = LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), @RespondentEmail = u.Email FROM dbo.UserDetails AS u WHERE u.UserId = @RespondentId;

        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1 FROM dbo.Survey WITH (UPDLOCK) WHERE Id = @Id AND Status = 2 AND Audience = @RespondentType;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -30 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            IF @ResponseId IS NOT NULL AND @RespondentType <> 3
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            -- Every answer is of a question of the survey; an option of its own question, only for a choice question; a text only for a text question, at most
            -- 1000 characters; a single-choice question takes one option; an option once.
            IF EXISTS (SELECT 1 FROM @A AS a LEFT JOIN dbo.SurveyQuestion AS q ON q.Id = a.QuestionId AND q.SurveyId = @Id
                       WHERE q.Id IS NULL
                          OR (a.OptionId IS NOT NULL AND (q.QuestionType = 1 OR NOT EXISTS (SELECT 1 FROM dbo.SurveyOption AS o WHERE o.Id = a.OptionId AND o.QuestionId = q.Id)))
                          OR (a.AnswerText IS NOT NULL AND (q.QuestionType <> 1 OR LEN(a.AnswerText) > 1000)))
               OR EXISTS (SELECT 1 FROM @A AS a INNER JOIN dbo.SurveyQuestion AS q ON q.Id = a.QuestionId WHERE q.QuestionType IN (1, 2) GROUP BY a.QuestionId HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @A WHERE OptionId IS NOT NULL GROUP BY OptionId HAVING COUNT(1) > 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = @Id AND q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @A AS a WHERE a.QuestionId = q.Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -29 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            IF @ResponseId IS NULL
            BEGIN
                INSERT INTO dbo.SurveyResponse (SurveyId, EventId, RespondentType, RespondentId, RespondentName, RespondentEmail)
                VALUES (@Id, @EventId, @RespondentType, @RespondentId, ISNULL(NULLIF(LTRIM(RTRIM(@RespondentName)), N''), N'-'), NULLIF(LTRIM(RTRIM(@RespondentEmail)), N''));
                SET @ResponseId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                DELETE FROM dbo.SurveyAnswer WHERE ResponseId = @ResponseId;
                UPDATE dbo.SurveyResponse SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @ResponseId;
                SET @IsUpdate = 1;
            END

            INSERT INTO dbo.SurveyAnswer (ResponseId, QuestionId, OptionId, AnswerText)
            SELECT @ResponseId, QuestionId, OptionId, AnswerText FROM @A;

            COMMIT TRANSACTION;
            SELECT @ResponseId AS Result, @IsUpdate AS IsUpdate;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 10  -- results: header, questions with their answer counts, options with their counts
    BEGIN
        -- An event survey has responses of its own event only, so the event filter is dropped for it (the counts then need no join to the responses).
        SELECT @Found = 1, @CurrentEvent = EventId FROM dbo.Survey WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SET @EventId = CASE WHEN @CurrentEvent IS NULL THEN @EventId END;

        SELECT s.Id AS SurveyId, s.Title, ISNULL(@CurrentEvent, @EventId) AS EventId,
               (SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id AND (@EventId IS NULL OR r.EventId = @EventId)) AS ResponseCount
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND @Found = 1;

        SELECT q.Id, q.Text, q.QuestionType, q.SortOrder,
               (SELECT COUNT(DISTINCT a.ResponseId) FROM dbo.SurveyAnswer AS a INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
                WHERE a.QuestionId = q.Id AND (@EventId IS NULL OR r.EventId = @EventId)) AS AnswerCount
        FROM dbo.SurveyQuestion AS q
        WHERE q.SurveyId = @Id AND @Found = 1
        ORDER BY q.SortOrder, q.Id
        OPTION (RECOMPILE);

        SELECT o.Id, o.QuestionId, o.Text, o.SortOrder,
               (SELECT COUNT(1) FROM dbo.SurveyAnswer AS a INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
                WHERE a.QuestionId = o.QuestionId AND a.OptionId = o.Id AND (@EventId IS NULL OR r.EventId = @EventId)) AS [Count]
        FROM dbo.SurveyOption AS o
        INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId
        WHERE q.SurveyId = @Id AND @Found = 1
        ORDER BY q.SortOrder, o.SortOrder, o.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 11  -- text answers of one question: one page (newest first), then the total count
    BEGIN
        SELECT @Found = 1, @CurrentEvent = s.EventId FROM dbo.Survey AS s INNER JOIN dbo.SurveyQuestion AS q ON q.SurveyId = s.Id
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0 AND q.Id = @QuestionId;
        SET @EventId = CASE WHEN @CurrentEvent IS NULL THEN @EventId END;

        SELECT a.AnswerText, r.SubmittedAt
        FROM dbo.SurveyAnswer AS a
        INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
        WHERE a.QuestionId = @QuestionId AND a.OptionId IS NULL AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
        ORDER BY a.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.SurveyAnswer AS a
        INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
        WHERE a.QuestionId = @QuestionId AND a.OptionId IS NULL AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 12  -- respondents: one page, then the total count
    BEGIN
        SELECT @Found = 1, @CurrentEvent = EventId FROM dbo.Survey WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SET @EventId = CASE WHEN @CurrentEvent IS NULL THEN @EventId END;

        -- The page is cut from the narrow index first (plain ORDER BY columns, so the default sort reads IX_SurveyResponse_SurveyId_SubmittedAt in order with no
        -- sort), then the page rows are joined; a CASE in the ORDER BY made deep pages sort and read the whole table (306,558 reads at page 5,000, fixed).
        DECLARE @Page TABLE (RowNo int NOT NULL PRIMARY KEY, Id int NOT NULL);
        IF @SortBy = N'name'
            INSERT INTO @Page (RowNo, Id)
            SELECT ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortDescending = 0 THEN r.RespondentName END ASC, CASE WHEN @SortDescending = 1 THEN r.RespondentName END DESC, r.Id DESC), r.Id
            FROM dbo.SurveyResponse AS r
            WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.RespondentName END ASC, CASE WHEN @SortDescending = 1 THEN r.RespondentName END DESC, r.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            INSERT INTO @Page (RowNo, Id)
            SELECT ROW_NUMBER() OVER (ORDER BY r.SubmittedAt ASC, r.Id ASC), r.Id
            FROM dbo.SurveyResponse AS r
            WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
            ORDER BY r.SubmittedAt ASC, r.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (RowNo, Id)
            SELECT ROW_NUMBER() OVER (ORDER BY r.SubmittedAt DESC, r.Id DESC), r.Id
            FROM dbo.SurveyResponse AS r
            WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
            ORDER BY r.SubmittedAt DESC, r.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT r.Id AS ResponseId, r.RespondentName AS Name, r.RespondentEmail AS Email, e.Name AS EventName, r.SubmittedAt
        FROM @Page AS p
        INNER JOIN dbo.SurveyResponse AS r ON r.Id = p.Id
        INNER JOIN dbo.Event AS e ON e.Id = r.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM dbo.SurveyResponse AS r WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 13  -- evaluations: one page of the events of the organisation with their staff evaluation counts, then the total count
    BEGIN
        -- The page of events is cut first (a derived table with OFFSET / FETCH on dbo.Event), then the evaluation counts and the time zone conversion run for the rows of the page only.
        WITH page AS
        (
            SELECT e.Id, e.Name, e.StartsAtUtc, e.TimeZoneId
            FROM dbo.Event AS e
            WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.Name END ASC,
                     CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.Name END DESC,
                     CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 0 THEN e.StartsAtUtc END DESC,
                     CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 1 THEN e.StartsAtUtc END ASC,
                     e.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT p.Id AS EventId, p.Name AS EventName, CAST(p.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE p.TimeZoneId AS datetime2(0)) AS StartsAt,
               ec.EvaluationCount, ec.MyEvaluationAt
        FROM page AS p
        OUTER APPLY (SELECT COUNT(1) AS EvaluationCount, MAX(CASE WHEN r.RespondentId = @UserId THEN r.SubmittedAt END) AS MyEvaluationAt
                     FROM dbo.SurveyResponse AS r WITH (FORCESEEK) WHERE r.EventId = p.Id AND r.RespondentType = 3) AS ec
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 0 THEN p.StartsAtUtc END DESC,
                 CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 1 THEN p.StartsAtUtc END ASC,
                 p.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM dbo.Event AS e
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 14  -- the file name of the survey image (the staff download)
    BEGIN
        SELECT CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS int) AS Result, s.ImageFile AS FileName
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0
        UNION ALL
        SELECT 0, NULL
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Survey AS s WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
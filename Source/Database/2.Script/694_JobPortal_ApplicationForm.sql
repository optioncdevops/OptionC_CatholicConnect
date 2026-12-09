-- 694_JobPortal_ApplicationForm.sql
-- Job Portal, phase JP1b (2026-12-04, Doc/Migration/JobPortal/README.md decision JP-D20 and section 3.4 step 6; .claude/phases/JobPortal/phase-1b-application-forms/PHASE.md):
-- the application form of a job (the questions a seeker answers in JP4) and the form templates of a posting unit.
--
--   JobPortal.JobQuestion          a question of a job's form, in the poster's order (SortOrder 1, 2, 3 ...): Kind 1 Short Text, 2 Long Text, 3 Yes / No,
--                                  4 Single Choice, 5 Multiple Choice, 6 Number, 7 Date, 8 File, 9 Link; Text 1 to 300 characters, HelpText up to 500, IsRequired
--   JobPortal.JobQuestionOption    an option of a Yes / No (always "Yes" then "No", texts set by the server), Single Choice or Multiple Choice question (2 to 20,
--                                  texts 1 to 150 and unique within the question); IsScreenOut marks an answer that is "Not qualified" (JP4), at least one option
--                                  of a question is not screen-out
--   JobPortal.Job.FormLockedAt     (new column) set by JP4 when the first application arrives: from then on every existing question comes back unchanged and new
--                                  questions are optional (questions are never deleted once locked, so answers always find their question by id)
--   JobPortal.FormTemplate         a named form of a posting unit (UnitKind 1 diocese, 2 parish, 3 organization + UnitId, from fn_PosterUnit, like Employer): the
--                                  resume and cover-letter modes (1 Required, 2 Optional, 3 Hidden) and its questions; the name is unique per unit among live
--                                  templates; soft delete
--   JobPortal.FormTemplateQuestion, FormTemplateOption   the questions and options of a template (same columns and rules as JobQuestion, JobQuestionOption)
--   JobPortal.fn_FormQuestion(@Questions), fn_FormQuestionOption(@Questions)   the questions and options of a JSON question set, read with OPENJSON (scalars
--                                  read as text and converted with TRY_CONVERT, so a wrong type is a refusal, never an error); texts trimmed, Yes / No texts set
--   JobPortal.fn_FormQuestionsInvalid(@Questions)   one row, Invalid = 1 when the set breaks a rule of PHASE.md section 2: not a JSON array of objects, more than
--                                  20 questions, a kind outside 1 to 9, a text outside 1 to 300 or a help text over 500 characters, options on a kind without options,
--                                  a Yes / No without exactly two options, a choice question without 2 to 20 options, an option text outside 1 to 150 or repeated in
--                                  its question, every option screen-out, an id that is not a positive whole number or that appears twice
--
-- The question set travels as one nvarchar(max) JSON array (@Questions), built by the API with System.Text.Json:
--   [{"Id": 12 | null, "Kind": 1..9, "Text": "...", "HelpText": "..." | null, "IsRequired": true | false, "Options": [{"Id": 30 | null, "Text": "...", "IsScreenOut": false}]}]
--
-- JobPortal.usp_JobForm_Manage, @ActionId in ascending order with no gap (scoped to the jobs of fn_PosterUnit(@AccountId)):
--   1 (DefaultNumber.One)    get the form of a job: the job (JobId, IsLocked), then its questions, then their options (three result sets; no job row = not found)
--   2 (DefaultNumber.Two)    save the form of a Draft, Scheduled or Open job: replaces the set; ids sent back keep their rows (and their future answers); Result 1
--   any other value: THROW 50001.
-- JobPortal.usp_FormTemplate_Manage, @ActionId in ascending order with no gap (scoped to the templates of fn_PosterUnit(@AccountId)):
--   1 (DefaultNumber.One)    insert a template with its questions; Result = the new id
--   2 (DefaultNumber.Two)    update a template: name, modes, and its questions replaced (a template's question ids are its own and nothing refers to them); Result 1
--   3 (DefaultNumber.Three)  delete a template (soft); Result 1
--   4 (DefaultNumber.Four)   get one template: the template, then its questions, then their options (three result sets; no template row = not found)
--   5 (DefaultNumber.Five)   list: one page (name prefix search, sort whitelist Name (default) or UpdatedAt, tie-breaker Id) with the question count, then the total
--   any other value: THROW 50001.
-- JobPortal.usp_Job_Manage is re-created with the full text of 692 and one change: 9 (duplicate) copies the questions and options of the form into the new Draft
-- inside its transaction; the copy is not locked. Parameters, ActionIds 1 to 12 and result shapes are unchanged.
--
-- Result codes of the write actions (JobPortal Infrastructure enum JobManageStatus): -1 not found (or not of the poster's unit), -2 not a Poster, -4 the job is
-- Closed (closed by hand, or published with a closing date that has passed), -6 the question set (or a template's name or modes) breaks a rule, or an id sent is
-- not a question or option of this job, -7 the form is locked and the change is not allowed, -8 another live template of the unit has the name, 1 done.
-- A refusal inside a transaction COMMITs its own empty transaction (nothing was written), so a caller's transaction stays intact.
--
-- Indexes: IX_JobQuestion_JobId (JobId, SortOrder), IX_JobQuestionOption_QuestionId (QuestionId, SortOrder), UX_FormTemplate_UnitKind_UnitId_Name (unique, live rows,
-- INCLUDE CreatedAt, UpdatedAt: the list seeks it for the unit and the name prefix), IX_FormTemplate_CreatedBy, IX_FormTemplate_UpdatedBy (filtered),
-- IX_FormTemplateQuestion_TemplateId (TemplateId, SortOrder), IX_FormTemplateOption_QuestionId (QuestionId, SortOrder): every foreign-key column has an index
-- (rule 0.28.7). Relied on as well: PK_Job, IX_Job_Owner (691).
-- Plan check (2026-12-04): action 5 of usp_FormTemplate_Manage seeks UX_FormTemplate_UnitKind_UnitId_Name for the poster's unit (a unit has a handful to a few
-- hundred templates); the question count is read for the page only. Check script:
-- Source/Tests/Database/JobPortal/phase-1b-application-forms/db-test-694-forms.sql (cases and plan, rolled back).
-- Depends on: 672_JobPortal_Schema.sql, 674_JobPortal_Account.sql, 691_JobPortal_Job.sql, 692_JobPortal_Job_ReviewFixes.sql. Safe to run more than once.
-- Run with sqlcmd -C -I -b (filtered indexes need QUOTED_IDENTIFIER ON).

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'JobPortal.Job', N'FormLockedAt') IS NULL
    ALTER TABLE JobPortal.Job ADD FormLockedAt datetime2(3) NULL;
GO

IF OBJECT_ID(N'JobPortal.JobQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobQuestion
    (
        Id         int           IDENTITY(1, 1) NOT NULL,
        JobId      int           NOT NULL,
        SortOrder  tinyint       NOT NULL,
        Kind       tinyint       NOT NULL,
        Text       nvarchar(300) NOT NULL,
        HelpText   nvarchar(500) NULL,
        IsRequired bit           NOT NULL CONSTRAINT DF_JobQuestion_IsRequired DEFAULT (0),
        CONSTRAINT PK_JobQuestion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_JobQuestion_Kind CHECK (Kind BETWEEN 1 AND 9),
        CONSTRAINT CK_JobQuestion_SortOrder CHECK (SortOrder BETWEEN 1 AND 20),
        CONSTRAINT CK_JobQuestion_Text CHECK (LEN(Text) > 0),
        CONSTRAINT FK_JobQuestion_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobQuestion') AND name = N'IX_JobQuestion_JobId')
    CREATE INDEX IX_JobQuestion_JobId ON JobPortal.JobQuestion (JobId, SortOrder);
GO

IF OBJECT_ID(N'JobPortal.JobQuestionOption', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobQuestionOption
    (
        Id          int           IDENTITY(1, 1) NOT NULL,
        QuestionId  int           NOT NULL,
        SortOrder   tinyint       NOT NULL,
        Text        nvarchar(150) NOT NULL,
        IsScreenOut bit           NOT NULL CONSTRAINT DF_JobQuestionOption_IsScreenOut DEFAULT (0),
        CONSTRAINT PK_JobQuestionOption PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_JobQuestionOption_SortOrder CHECK (SortOrder BETWEEN 1 AND 20),
        CONSTRAINT CK_JobQuestionOption_Text CHECK (LEN(Text) > 0),
        CONSTRAINT FK_JobQuestionOption_JobQuestion FOREIGN KEY (QuestionId) REFERENCES JobPortal.JobQuestion (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.JobQuestionOption') AND name = N'IX_JobQuestionOption_QuestionId')
    CREATE INDEX IX_JobQuestionOption_QuestionId ON JobPortal.JobQuestionOption (QuestionId, SortOrder);
GO

IF OBJECT_ID(N'JobPortal.FormTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.FormTemplate
    (
        Id              int           IDENTITY(1, 1) NOT NULL,
        UnitKind        tinyint       NOT NULL,
        UnitId          int           NOT NULL,
        Name            nvarchar(100) NOT NULL,
        ResumeMode      tinyint       NOT NULL CONSTRAINT DF_FormTemplate_ResumeMode DEFAULT (1),
        CoverLetterMode tinyint       NOT NULL CONSTRAINT DF_FormTemplate_CoverLetterMode DEFAULT (2),
        IsDeleted       bit           NOT NULL CONSTRAINT DF_FormTemplate_IsDeleted DEFAULT (0),
        CreatedBy       int           NOT NULL,
        CreatedAt       datetime2(3)  NOT NULL CONSTRAINT DF_FormTemplate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int           NULL,
        UpdatedAt       datetime2(3)  NULL,
        CONSTRAINT PK_FormTemplate PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_FormTemplate_UnitKind CHECK (UnitKind BETWEEN 1 AND 3),
        CONSTRAINT CK_FormTemplate_Name CHECK (LEN(Name) > 0),
        CONSTRAINT CK_FormTemplate_ResumeMode CHECK (ResumeMode BETWEEN 1 AND 3),
        CONSTRAINT CK_FormTemplate_CoverLetterMode CHECK (CoverLetterMode BETWEEN 1 AND 3),
        CONSTRAINT FK_FormTemplate_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_FormTemplate_UpdatedBy FOREIGN KEY (UpdatedBy) REFERENCES JobPortal.Account (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.FormTemplate') AND name = N'UX_FormTemplate_UnitKind_UnitId_Name')
    CREATE UNIQUE INDEX UX_FormTemplate_UnitKind_UnitId_Name ON JobPortal.FormTemplate (UnitKind, UnitId, Name) INCLUDE (CreatedAt, UpdatedAt) WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.FormTemplate') AND name = N'IX_FormTemplate_CreatedBy')
    CREATE INDEX IX_FormTemplate_CreatedBy ON JobPortal.FormTemplate (CreatedBy);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.FormTemplate') AND name = N'IX_FormTemplate_UpdatedBy')
    CREATE INDEX IX_FormTemplate_UpdatedBy ON JobPortal.FormTemplate (UpdatedBy) WHERE UpdatedBy IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.FormTemplateQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.FormTemplateQuestion
    (
        Id         int           IDENTITY(1, 1) NOT NULL,
        TemplateId int           NOT NULL,
        SortOrder  tinyint       NOT NULL,
        Kind       tinyint       NOT NULL,
        Text       nvarchar(300) NOT NULL,
        HelpText   nvarchar(500) NULL,
        IsRequired bit           NOT NULL CONSTRAINT DF_FormTemplateQuestion_IsRequired DEFAULT (0),
        CONSTRAINT PK_FormTemplateQuestion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_FormTemplateQuestion_Kind CHECK (Kind BETWEEN 1 AND 9),
        CONSTRAINT CK_FormTemplateQuestion_SortOrder CHECK (SortOrder BETWEEN 1 AND 20),
        CONSTRAINT CK_FormTemplateQuestion_Text CHECK (LEN(Text) > 0),
        CONSTRAINT FK_FormTemplateQuestion_FormTemplate FOREIGN KEY (TemplateId) REFERENCES JobPortal.FormTemplate (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.FormTemplateQuestion') AND name = N'IX_FormTemplateQuestion_TemplateId')
    CREATE INDEX IX_FormTemplateQuestion_TemplateId ON JobPortal.FormTemplateQuestion (TemplateId, SortOrder);
GO

IF OBJECT_ID(N'JobPortal.FormTemplateOption', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.FormTemplateOption
    (
        Id          int           IDENTITY(1, 1) NOT NULL,
        QuestionId  int           NOT NULL,
        SortOrder   tinyint       NOT NULL,
        Text        nvarchar(150) NOT NULL,
        IsScreenOut bit           NOT NULL CONSTRAINT DF_FormTemplateOption_IsScreenOut DEFAULT (0),
        CONSTRAINT PK_FormTemplateOption PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_FormTemplateOption_SortOrder CHECK (SortOrder BETWEEN 1 AND 20),
        CONSTRAINT CK_FormTemplateOption_Text CHECK (LEN(Text) > 0),
        CONSTRAINT FK_FormTemplateOption_FormTemplateQuestion FOREIGN KEY (QuestionId) REFERENCES JobPortal.FormTemplateQuestion (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.FormTemplateOption') AND name = N'IX_FormTemplateOption_QuestionId')
    CREATE INDEX IX_FormTemplateOption_QuestionId ON JobPortal.FormTemplateOption (QuestionId, SortOrder);
GO

-- the questions of a JSON question set: Position 0, 1, 2 ... (array order); a set that is not a JSON array reads as empty (fn_FormQuestionsInvalid refuses it)
CREATE OR ALTER FUNCTION JobPortal.fn_FormQuestion(@Questions nvarchar(max))
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(j.[key] AS int) AS Position,
           CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit) AS IsObject,
           q.IdText,
           TRY_CONVERT(int, q.IdText) AS Id,
           TRY_CONVERT(int, q.KindText) AS Kind,
           TRIM(q.Text) AS Text,
           NULLIF(TRIM(q.HelpText), N'') AS HelpText,
           ISNULL(TRY_CONVERT(bit, q.IsRequiredText), 0) AS IsRequired,
           q.Options,
           q.OptionsText
    FROM OPENJSON(CASE WHEN ISJSON(@Questions) = 1 AND LEFT(LTRIM(@Questions), 1) = N'[' THEN @Questions ELSE N'[]' END) AS j
    OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
        WITH (IdText nvarchar(max) N'$.Id', KindText nvarchar(max) N'$.Kind', Text nvarchar(max) N'$.Text', HelpText nvarchar(max) N'$.HelpText',
              IsRequiredText nvarchar(max) N'$.IsRequired', Options nvarchar(max) N'$.Options' AS JSON, OptionsText nvarchar(max) N'$.Options') AS q
);
GO

-- the options of a JSON question set: QuestionPosition and Position 0, 1, 2 ...; a Yes / No question's options are "Yes" then "No" whatever was sent
CREATE OR ALTER FUNCTION JobPortal.fn_FormQuestionOption(@Questions nvarchar(max))
RETURNS TABLE
AS
RETURN
(
    SELECT q.Position AS QuestionPosition,
           q.Kind,
           TRY_CAST(o.[key] AS int) AS Position,
           CAST(CASE WHEN o.type = 5 THEN 1 ELSE 0 END AS bit) AS IsObject,
           x.IdText,
           TRY_CONVERT(int, x.IdText) AS Id,
           CASE WHEN q.Kind = 3 THEN CASE WHEN o.[key] = N'0' THEN N'Yes' ELSE N'No' END ELSE TRIM(x.Text) END AS Text,
           ISNULL(TRY_CONVERT(bit, x.IsScreenOutText), 0) AS IsScreenOut
    FROM JobPortal.fn_FormQuestion(@Questions) AS q
    CROSS APPLY OPENJSON(ISNULL(q.Options, N'[]')) AS o
    OUTER APPLY OPENJSON(CASE WHEN o.type = 5 THEN o.value ELSE N'{}' END)
        WITH (IdText nvarchar(max) N'$.Id', Text nvarchar(max) N'$.Text', IsScreenOutText nvarchar(max) N'$.IsScreenOut') AS x
);
GO

-- one row: Invalid = 1 when the question set breaks a rule (the header lists them)
CREATE OR ALTER FUNCTION JobPortal.fn_FormQuestionsInvalid(@Questions nvarchar(max))
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE
               WHEN ISNULL(ISJSON(@Questions), 0) = 0 OR LEFT(LTRIM(@Questions), 1) <> N'[' THEN 1
               WHEN (SELECT COUNT(1) FROM JobPortal.fn_FormQuestion(@Questions)) > 20 THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestion(@Questions) AS q
                            WHERE q.IsObject = 0 OR q.Kind IS NULL OR q.Kind NOT BETWEEN 1 AND 9 OR q.Text IS NULL OR LEN(q.Text) NOT BETWEEN 1 AND 300
                               OR LEN(ISNULL(q.HelpText, N'')) > 500 OR (q.IdText IS NOT NULL AND ISNULL(q.Id, 0) < 1)
                               OR (q.Options IS NULL AND q.OptionsText IS NOT NULL) OR LEFT(q.Options, 1) = N'{') THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestion(@Questions) AS q WHERE q.Id IS NOT NULL GROUP BY q.Id HAVING COUNT(1) > 1) THEN 1
               WHEN EXISTS (SELECT 1
                            FROM JobPortal.fn_FormQuestion(@Questions) AS q
                            LEFT JOIN (SELECT o.QuestionPosition, COUNT(1) AS OptionCount, SUM(CASE WHEN o.IsScreenOut = 0 THEN 1 ELSE 0 END) AS KeepCount
                                       FROM JobPortal.fn_FormQuestionOption(@Questions) AS o
                                       GROUP BY o.QuestionPosition) AS c ON c.QuestionPosition = q.Position
                            WHERE (q.Kind NOT IN (3, 4, 5) AND ISNULL(c.OptionCount, 0) > 0)
                               OR (q.Kind = 3 AND ISNULL(c.OptionCount, 0) <> 2)
                               OR (q.Kind IN (4, 5) AND ISNULL(c.OptionCount, 0) NOT BETWEEN 2 AND 20)
                               OR (q.Kind IN (3, 4, 5) AND ISNULL(c.KeepCount, 0) = 0)) THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestionOption(@Questions) AS o
                            WHERE o.IsObject = 0 OR (o.IdText IS NOT NULL AND ISNULL(o.Id, 0) < 1)
                               OR (o.Kind IN (4, 5) AND (o.Text IS NULL OR LEN(o.Text) NOT BETWEEN 1 AND 150))) THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestionOption(@Questions) AS o WHERE o.Kind IN (4, 5) GROUP BY o.QuestionPosition, o.Text HAVING COUNT(1) > 1) THEN 1
               WHEN EXISTS (SELECT 1 FROM JobPortal.fn_FormQuestionOption(@Questions) AS o WHERE o.Id IS NOT NULL GROUP BY o.Id HAVING COUNT(1) > 1) THEN 1
               ELSE 0
           END AS bit) AS Invalid
);
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_JobForm_Manage
    @ActionId  int,
    @AccountId int,
    @Id        int           = NULL,
    @Questions nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @JobId int, @Status tinyint, @Closing date, @LockedAt datetime2(3), @Invalid bit, @Refusal int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId = 1        -- the form of a job: the job, its questions, their options
    BEGIN
        SELECT @JobId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id AS JobId, CAST(CASE WHEN j.FormLockedAt IS NULL THEN 0 ELSE 1 END AS bit) AS IsLocked FROM JobPortal.Job AS j WHERE j.Id = @JobId;
        SELECT q.Id, CAST(q.Kind AS int) AS Kind, q.Text, q.HelpText, q.IsRequired FROM JobPortal.JobQuestion AS q WHERE q.JobId = @JobId ORDER BY q.SortOrder, q.Id;
        SELECT o.QuestionId, o.Id, o.Text, o.IsScreenOut
        FROM JobPortal.JobQuestionOption AS o
        JOIN JobPortal.JobQuestion AS q ON q.Id = o.QuestionId
        WHERE q.JobId = @JobId
        ORDER BY q.SortOrder, o.SortOrder, o.Id;
    END
    ELSE IF @ActionId = 2        -- save the form: the set replaces the job's questions; ids sent back keep their rows
    BEGIN
        IF @UnitId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @Q TABLE (Position int NOT NULL PRIMARY KEY, Id int NULL, Kind tinyint NOT NULL, Text nvarchar(300) NOT NULL, HelpText nvarchar(500) NULL, IsRequired bit NOT NULL);
        DECLARE @O TABLE (QuestionPosition int NOT NULL, Position int NOT NULL, Id int NULL, Text nvarchar(150) NOT NULL, IsScreenOut bit NOT NULL, PRIMARY KEY (QuestionPosition, Position));
        DECLARE @NewQuestion TABLE (Position int NOT NULL PRIMARY KEY, Id int NOT NULL);

        SELECT @Invalid = Invalid FROM JobPortal.fn_FormQuestionsInvalid(@Questions);
        IF @Invalid = 0
        BEGIN
            INSERT INTO @Q (Position, Id, Kind, Text, HelpText, IsRequired)
            SELECT Position, Id, Kind, Text, HelpText, IsRequired FROM JobPortal.fn_FormQuestion(@Questions);
            INSERT INTO @O (QuestionPosition, Position, Id, Text, IsScreenOut)
            SELECT QuestionPosition, Position, Id, Text, IsScreenOut FROM JobPortal.fn_FormQuestionOption(@Questions);
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @Closing = ClosingDate, @LockedAt = FormLockedAt FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @Status IS NULL THEN -1
                     WHEN @Status = 3 OR (@Status = 2 AND @Closing < @Today) THEN -4        -- a Closed job (by hand or by its date)
                     WHEN @Invalid = 1 THEN -6
                     -- every question id sent is a question of this job, every option id an option of that same question
                     WHEN EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestion AS jq WHERE jq.Id = q.Id AND jq.JobId = @Id)) THEN -6
                     WHEN EXISTS (SELECT 1 FROM @O AS o JOIN @Q AS q ON q.Position = o.QuestionPosition
                                  WHERE o.Id IS NOT NULL
                                    AND (q.Id IS NULL OR NOT EXISTS (SELECT 1 FROM JobPortal.JobQuestionOption AS jo WHERE jo.Id = o.Id AND jo.QuestionId = q.Id))) THEN -6
                     -- locked (JP4 received an application): existing questions unchanged and kept, new questions optional
                     WHEN @LockedAt IS NOT NULL AND (
                             EXISTS (SELECT 1 FROM JobPortal.JobQuestion AS jq WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id = jq.Id))
                          OR EXISTS (SELECT 1 FROM @Q AS q JOIN JobPortal.JobQuestion AS jq ON jq.Id = q.Id
                                     WHERE q.Kind <> jq.Kind OR q.IsRequired <> jq.IsRequired OR q.Text <> jq.Text COLLATE Latin1_General_BIN2
                                        OR ISNULL(q.HelpText, N'') <> ISNULL(jq.HelpText, N'') COLLATE Latin1_General_BIN2)
                          OR EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id IS NULL AND q.IsRequired = 1)
                          OR EXISTS (SELECT 1 FROM @O AS o JOIN @Q AS q ON q.Position = o.QuestionPosition WHERE q.Id IS NOT NULL AND o.Id IS NULL)
                          OR EXISTS (SELECT 1 FROM JobPortal.JobQuestionOption AS jo JOIN JobPortal.JobQuestion AS jq ON jq.Id = jo.QuestionId
                                     WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @O AS o WHERE o.Id = jo.Id))
                          OR EXISTS (SELECT 1 FROM @O AS o JOIN JobPortal.JobQuestionOption AS jo ON jo.Id = o.Id
                                     WHERE o.Text <> jo.Text COLLATE Latin1_General_BIN2 OR o.IsScreenOut <> jo.IsScreenOut)) THEN -7
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            -- options no longer sent (also those of removed questions), then the removed questions
            DELETE jo
            FROM JobPortal.JobQuestionOption AS jo
            JOIN JobPortal.JobQuestion AS jq ON jq.Id = jo.QuestionId
            WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @O AS o WHERE o.Id = jo.Id);
            DELETE jq FROM JobPortal.JobQuestion AS jq WHERE jq.JobId = @Id AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.Id = jq.Id);

            UPDATE jq
            SET SortOrder = q.Position + 1, Kind = q.Kind, Text = q.Text, HelpText = q.HelpText, IsRequired = q.IsRequired
            FROM JobPortal.JobQuestion AS jq
            JOIN @Q AS q ON q.Id = jq.Id;

            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Position, Kind, Text, HelpText, IsRequired FROM @Q WHERE Id IS NULL) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@Id, s.Position + 1, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Position, inserted.Id INTO @NewQuestion (Position, Id);
            UPDATE q SET Id = n.Id FROM @Q AS q JOIN @NewQuestion AS n ON n.Position = q.Position;

            UPDATE jo
            SET SortOrder = o.Position + 1, Text = o.Text, IsScreenOut = o.IsScreenOut
            FROM JobPortal.JobQuestionOption AS jo
            JOIN @O AS o ON o.Id = jo.Id;
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT q.Id, o.Position + 1, o.Text, o.IsScreenOut FROM @O AS o JOIN @Q AS q ON q.Position = o.QuestionPosition WHERE o.Id IS NULL;

            UPDATE JobPortal.Job SET UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_JobForm_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_FormTemplate_Manage
    @ActionId        int,
    @AccountId       int,
    @Id              int           = NULL,
    @Name            nvarchar(100) = NULL,
    @ResumeMode      tinyint       = NULL,
    @CoverLetterMode tinyint       = NULL,
    @Questions       nvarchar(max) = NULL,
    @PageNumber      int           = 1,
    @PageSize        int           = 10,
    @Search          nvarchar(100) = NULL,
    @SortBy          varchar(50)   = NULL,
    @SortDescending  bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @TemplateId int, @Invalid bit, @Refusal int, @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- 1 insert, 2 update: the name, the modes and the question set
    BEGIN
        DECLARE @Q TABLE (Position int NOT NULL PRIMARY KEY, Kind tinyint NOT NULL, Text nvarchar(300) NOT NULL, HelpText nvarchar(500) NULL, IsRequired bit NOT NULL);
        DECLARE @O TABLE (QuestionPosition int NOT NULL, Position int NOT NULL, Text nvarchar(150) NOT NULL, IsScreenOut bit NOT NULL, PRIMARY KEY (QuestionPosition, Position));
        DECLARE @NewQuestion TABLE (Position int NOT NULL PRIMARY KEY, Id int NOT NULL);

        SET @Name = TRIM(@Name);
        SELECT @Invalid = CASE WHEN LEN(ISNULL(@Name, N'')) = 0 OR ISNULL(@ResumeMode, 0) NOT BETWEEN 1 AND 3 OR ISNULL(@CoverLetterMode, 0) NOT BETWEEN 1 AND 3
                               THEN CAST(1 AS bit) ELSE Invalid END
        FROM JobPortal.fn_FormQuestionsInvalid(@Questions);
        IF @Invalid = 0        -- a template's question ids are its own: ids sent are ignored, the set is written again
        BEGIN
            INSERT INTO @Q (Position, Kind, Text, HelpText, IsRequired)
            SELECT Position, Kind, Text, HelpText, IsRequired FROM JobPortal.fn_FormQuestion(@Questions);
            INSERT INTO @O (QuestionPosition, Position, Text, IsScreenOut)
            SELECT QuestionPosition, Position, Text, IsScreenOut FROM JobPortal.fn_FormQuestionOption(@Questions);
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            IF @ActionId = 2
                SELECT @TemplateId = Id FROM JobPortal.FormTemplate WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @Id AND UnitKind = @UnitKind AND UnitId = @UnitId AND IsDeleted = 0;

            SET @Refusal =
                CASE WHEN @ActionId = 2 AND @TemplateId IS NULL THEN -1
                     WHEN @Invalid = 1 THEN -6
                     -- the name is unique per unit among live templates; the range lock keeps two saves of the same name from both passing
                     WHEN EXISTS (SELECT 1 FROM JobPortal.FormTemplate WITH (UPDLOCK, HOLDLOCK)
                                  WHERE UnitKind = @UnitKind AND UnitId = @UnitId AND Name = @Name AND IsDeleted = 0 AND Id <> ISNULL(@TemplateId, 0)) THEN -8
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO JobPortal.FormTemplate (UnitKind, UnitId, Name, ResumeMode, CoverLetterMode, CreatedBy)
                VALUES (@UnitKind, @UnitId, @Name, @ResumeMode, @CoverLetterMode, @AccountId);
                SET @TemplateId = SCOPE_IDENTITY();
            END
            ELSE
            BEGIN
                UPDATE JobPortal.FormTemplate
                SET Name = @Name, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @TemplateId;
                DELETE o FROM JobPortal.FormTemplateOption AS o JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId WHERE q.TemplateId = @TemplateId;
                DELETE FROM JobPortal.FormTemplateQuestion WHERE TemplateId = @TemplateId;
            END

            MERGE INTO JobPortal.FormTemplateQuestion AS t
            USING (SELECT Position, Kind, Text, HelpText, IsRequired FROM @Q) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (TemplateId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@TemplateId, s.Position + 1, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Position, inserted.Id INTO @NewQuestion (Position, Id);
            INSERT INTO JobPortal.FormTemplateOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT n.Id, o.Position + 1, o.Text, o.IsScreenOut FROM @O AS o JOIN @NewQuestion AS n ON n.Position = o.QuestionPosition;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @TemplateId ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3        -- delete (soft)
    BEGIN
        UPDATE JobPortal.FormTemplate
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now
        WHERE Id = @Id AND UnitKind = @UnitKind AND UnitId = @UnitId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -1 END AS Result;
    END
    ELSE IF @ActionId = 4        -- one template: the template, its questions, their options
    BEGIN
        SELECT @TemplateId = Id FROM JobPortal.FormTemplate WHERE Id = @Id AND UnitKind = @UnitKind AND UnitId = @UnitId AND IsDeleted = 0;

        SELECT t.Id, t.Name, CAST(t.ResumeMode AS int) AS ResumeMode, CAST(t.CoverLetterMode AS int) AS CoverLetterMode FROM JobPortal.FormTemplate AS t WHERE t.Id = @TemplateId;
        SELECT q.Id, CAST(q.Kind AS int) AS Kind, q.Text, q.HelpText, q.IsRequired FROM JobPortal.FormTemplateQuestion AS q WHERE q.TemplateId = @TemplateId ORDER BY q.SortOrder, q.Id;
        SELECT o.QuestionId, o.Id, o.Text, o.IsScreenOut
        FROM JobPortal.FormTemplateOption AS o
        JOIN JobPortal.FormTemplateQuestion AS q ON q.Id = o.QuestionId
        WHERE q.TemplateId = @TemplateId
        ORDER BY q.SortOrder, o.SortOrder, o.Id;
    END
    ELSE IF @ActionId = 5        -- list: one page with the question counts, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        WITH Page AS
        (
            SELECT t.Id, t.Name, ISNULL(t.UpdatedAt, t.CreatedAt) AS UpdatedAt
            FROM JobPortal.FormTemplate AS t
            WHERE t.UnitKind = @UnitKind AND t.UnitId = @UnitId AND t.IsDeleted = 0
              AND (@Pattern IS NULL OR t.Name LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 0 THEN ISNULL(t.UpdatedAt, t.CreatedAt) END ASC,
                     CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 1 THEN ISNULL(t.UpdatedAt, t.CreatedAt) END DESC,
                     CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 0 THEN t.Name END ASC,
                     CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 1 THEN t.Name END DESC,
                     t.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT p.Id, p.Name, (SELECT COUNT(1) FROM JobPortal.FormTemplateQuestion AS q WHERE q.TemplateId = p.Id) AS QuestionCount, p.UpdatedAt
        FROM Page AS p
        ORDER BY CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 0 THEN p.UpdatedAt END ASC,
                 CASE WHEN @SortBy = 'UpdatedAt' AND @SortDescending = 1 THEN p.UpdatedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, 'Name') <> 'UpdatedAt' AND @SortDescending = 1 THEN p.Name END DESC,
                 p.Id
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.FormTemplate AS t
        WHERE t.UnitKind = @UnitKind AND t.UnitId = @UnitId AND t.IsDeleted = 0
          AND (@Pattern IS NULL OR t.Name LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, N'JobPortal.usp_FormTemplate_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Job_Manage
    @ActionId                int,
    @AccountId               int,
    @Id                      int            = NULL,
    @HiringKind              tinyint        = NULL,
    @HiringId                int            = NULL,
    @CuriaOffice             nvarchar(150)  = NULL,
    @Title                   nvarchar(150)  = NULL,
    @CategoryId              int            = NULL,
    @EmploymentTypeId        tinyint        = NULL,
    @Openings                smallint       = NULL,
    @AboutRole               nvarchar(max)  = NULL,
    @Responsibilities        nvarchar(max)  = NULL,
    @RequiredQualifications  nvarchar(max)  = NULL,
    @PreferredQualifications nvarchar(max)  = NULL,
    @Benefits                nvarchar(max)  = NULL,
    @ExperienceLevelId       tinyint        = NULL,
    @EducationLevelId        tinyint        = NULL,
    @WorkplaceTypeId         tinyint        = NULL,
    @Location                nvarchar(200)  = NULL,
    @SalaryFrom              decimal(18, 2) = NULL,
    @SalaryTo                decimal(18, 2) = NULL,
    @CurrencyCode            char(3)        = NULL,
    @SalaryPer               tinyint        = NULL,
    @ShowSalary              bit            = NULL,
    @StartDate               date           = NULL,
    @ClosingDate             date           = NULL,
    @ContactName             nvarchar(100)  = NULL,
    @ContactEmail            nvarchar(255)  = NULL,
    @ContactPhone            nvarchar(20)   = NULL,
    @ApplyMethod             tinyint        = NULL,
    @ApplyUrl                nvarchar(500)  = NULL,
    @ResumeMode              tinyint        = NULL,
    @CoverLetterMode         tinyint        = NULL,
    @Skills                  nvarchar(max)  = NULL,
    @Languages               nvarchar(max)  = NULL,
    @Requirements            nvarchar(max)  = NULL,
    @PublishAt               datetime2(3)   = NULL,
    @FileName                nvarchar(100)  = NULL,
    @FileTitle               nvarchar(150)  = NULL,
    @State                   tinyint        = NULL,
    @PageNumber              int            = 1,
    @PageSize                int            = 10,
    @Search                  nvarchar(100)  = NULL,
    @SortBy                  varchar(50)    = NULL,
    @SortDescending          bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UnitKind tinyint, @UnitId int, @HiringName nvarchar(250), @Status tinyint, @OldClosing date, @OldPublishAt datetime2(3), @NewId int,
            @OldFile nvarchar(100), @OldFile2 nvarchar(100), @OldTitle nvarchar(150), @JobHiringKind tinyint, @JobHiringId int, @JobCategoryId int,
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(DATEADD(HOUR, -12, SYSUTCDATETIME()) AS date);        -- the earliest calendar date anywhere
    SELECT @UnitKind = UnitKind, @UnitId = UnitId FROM JobPortal.fn_PosterUnit(@AccountId);

    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9, 10, 11) AND @UnitId IS NULL
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF @ActionId IN (1, 2)        -- insert or update: the hiring unit and the lookups are checked first
    BEGIN
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @HiringKind AND HiringId = @HiringId;
        IF @HiringName IS NULL
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @CategoryId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.EmploymentType WHERE Id = @EmploymentTypeId)
           OR NOT EXISTS (SELECT 1 FROM JobPortal.WorkplaceType WHERE Id = @WorkplaceTypeId)
           OR (@ExperienceLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.ExperienceLevel WHERE Id = @ExperienceLevelId))
           OR (@EducationLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel WHERE Id = @EducationLevelId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SET @CuriaOffice = CASE WHEN @UnitKind = 1 THEN @CuriaOffice END;        -- a Curia office belongs to a diocese job only
        SET @ApplyUrl = CASE WHEN @ApplyMethod = 2 THEN @ApplyUrl END;
    END

    IF @ActionId = 1        -- insert a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            VALUES (@UnitKind, @UnitId, @HiringKind, @HiringId, @HiringName, @CuriaOffice, @Title, @CategoryId, @EmploymentTypeId, @Openings, @AboutRole,
                    @Responsibilities, @RequiredQualifications, @PreferredQualifications, @Benefits, @ExperienceLevelId, @EducationLevelId, @WorkplaceTypeId,
                    @Location, @SalaryFrom, @SalaryTo, ISNULL(@CurrencyCode, 'USD'), @SalaryPer, ISNULL(@ShowSalary, 0), @StartDate, @ClosingDate, @ContactName,
                    @ContactEmail, @ContactPhone, @ApplyMethod, @ApplyUrl, @ResumeMode, @CoverLetterMode, @AccountId);
            SET @NewId = SCOPE_IDENTITY();
            EXEC JobPortal.usp_Job_SaveLists @Id = @NewId, @Skills = @Skills, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2        -- update a Draft, Scheduled or Open job
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET HiringKind = @HiringKind, HiringId = @HiringId, HiringName = @HiringName, CuriaOffice = @CuriaOffice, Title = @Title, CategoryId = @CategoryId,
                EmploymentTypeId = @EmploymentTypeId, Openings = @Openings, AboutRole = @AboutRole, Responsibilities = @Responsibilities,
                RequiredQualifications = @RequiredQualifications, PreferredQualifications = @PreferredQualifications, Benefits = @Benefits,
                ExperienceLevelId = @ExperienceLevelId, EducationLevelId = @EducationLevelId, WorkplaceTypeId = @WorkplaceTypeId, Location = @Location,
                SalaryFrom = @SalaryFrom, SalaryTo = @SalaryTo, CurrencyCode = ISNULL(@CurrencyCode, 'USD'), SalaryPer = @SalaryPer, ShowSalary = ISNULL(@ShowSalary, 0),
                StartDate = @StartDate, ClosingDate = @ClosingDate, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
                ApplyMethod = @ApplyMethod, ApplyUrl = @ApplyUrl, ResumeMode = @ResumeMode, CoverLetterMode = @CoverLetterMode, UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            EXEC JobPortal.usp_Job_SaveLists @Id = @Id, @Skills = @Skills, @Languages = @Languages, @Requirements = @Requirements;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3        -- delete a Draft (soft); the API removes its files
    BEGIN
        UPDATE JobPortal.Job
        SET IsDeleted = 1, UpdatedBy = @AccountId, UpdatedAt = @Now, @OldFile = CoverFileName, @OldFile2 = DescriptionFileName, @Status = Status
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0 AND Status = 1;

        IF @@ROWCOUNT = 1
            SELECT 1 AS Result, @OldFile AS CoverFileName, @OldFile2 AS DescriptionFileName;
        ELSE
            SELECT CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0) THEN -4 ELSE -1 END AS Result,
                   CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName;
    END
    ELSE IF @ActionId = 4        -- one job with its lists
    BEGIN
        SELECT @NewId = Id FROM JobPortal.Job WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

        SELECT j.Id, j.HiringKind, j.HiringId, j.HiringName, j.CuriaOffice, j.Title, j.CategoryId, c.Name AS CategoryName, j.EmploymentTypeId,
               et.Name AS EmploymentTypeName, j.Openings, j.AboutRole, j.Responsibilities, j.RequiredQualifications, j.PreferredQualifications, j.Benefits,
               j.ExperienceLevelId, el.Name AS ExperienceLevelName, j.EducationLevelId, ed.Name AS EducationLevelName, j.WorkplaceTypeId, wt.Name AS WorkplaceTypeName,
               j.Location, j.SalaryFrom, j.SalaryTo, j.CurrencyCode, j.SalaryPer, j.ShowSalary, j.StartDate, j.ClosingDate, j.PublishAt, j.Status,
               CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State,
               j.ClosedAt, j.ContactName, j.ContactEmail, j.ContactPhone, j.ApplyMethod, j.ApplyUrl, j.ResumeMode, j.CoverLetterMode, j.ExternalClickCount,
               j.CoverFileName, j.DescriptionFileName, j.DescriptionFileTitle, e.LogoFileName AS EmployerLogoFileName,
               TRIM(CONCAT(a.FirstName, N' ', a.LastName)) AS PostedByName, j.CreatedAt, j.UpdatedAt
        FROM JobPortal.Job AS j
        JOIN dbo.InstitutionRoleCategory AS c ON c.Id = j.CategoryId
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        JOIN JobPortal.WorkplaceType AS wt ON wt.Id = j.WorkplaceTypeId
        JOIN JobPortal.Account AS a ON a.Id = j.CreatedBy
        LEFT JOIN JobPortal.ExperienceLevel AS el ON el.Id = j.ExperienceLevelId
        LEFT JOIN JobPortal.EducationLevel AS ed ON ed.Id = j.EducationLevelId
        LEFT JOIN JobPortal.Employer AS e ON e.UnitKind = j.OwnerKind AND e.UnitId = j.OwnerId
        WHERE j.Id = @NewId;

        SELECT k.Name FROM JobPortal.JobSkill AS s JOIN JobPortal.Skill AS k ON k.Id = s.SkillId WHERE s.JobId = @NewId ORDER BY s.SortOrder, k.Name;
        SELECT l.Name FROM JobPortal.JobLanguage AS l WHERE l.JobId = @NewId ORDER BY l.SortOrder;
        SELECT r.Text FROM JobPortal.JobRequirement AS r WHERE r.JobId = @NewId ORDER BY r.SortOrder;
    END
    ELSE IF @ActionId = 5        -- My Jobs: one page, then the total count
    BEGIN
        DECLARE @Pattern nvarchar(400) = CASE WHEN NULLIF(TRIM(@Search), N'') IS NOT NULL
                                              THEN REPLACE(REPLACE(REPLACE(TRIM(@Search), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT j.Id, j.Title, j.HiringName, et.Name AS EmploymentTypeName, j.Location, j.ApplyMethod, st.State, j.ClosingDate, j.PublishAt, j.CreatedAt,
               CAST(CASE WHEN j.CoverFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
        FROM JobPortal.Job AS j
        JOIN JobPortal.EmploymentType AS et ON et.Id = j.EmploymentTypeId
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern)
          AND (@State IS NULL OR st.State = @State)
        ORDER BY CASE WHEN @SortBy = 'Title' AND @SortDescending = 0 THEN j.Title END ASC,
                 CASE WHEN @SortBy = 'Title' AND @SortDescending = 1 THEN j.Title END DESC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 0 THEN j.ClosingDate END ASC,
                 CASE WHEN @SortBy = 'ClosingDate' AND @SortDescending = 1 THEN j.ClosingDate END DESC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 0 THEN st.State END ASC,
                 CASE WHEN @SortBy = 'State' AND @SortDescending = 1 THEN st.State END DESC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 0 THEN j.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, 'CreatedAt') NOT IN ('Title', 'ClosingDate', 'State') AND @SortDescending = 1 THEN j.CreatedAt END DESC,
                 j.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1)
        FROM JobPortal.Job AS j
        CROSS APPLY (SELECT CAST(CASE WHEN j.Status = 1 THEN 1 WHEN j.Status = 3 OR j.ClosingDate < @Today THEN 4 WHEN j.PublishAt > @Now THEN 2 ELSE 3 END AS tinyint) AS State) AS st
        WHERE j.OwnerKind = @UnitKind AND j.OwnerId = @UnitId AND j.IsDeleted = 0
          AND (@Pattern IS NULL OR j.Title LIKE @Pattern)
          AND (@State IS NULL OR st.State = @State)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (6, 7, 8)        -- 6 publish or re-schedule, 7 close, 8 reopen
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Status = Status, @OldClosing = ClosingDate, @OldPublishAt = PublishAt, @JobHiringKind = HiringKind, @JobHiringId = HiringId,
                   @JobCategoryId = CategoryId
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            SET @PublishAt = CASE WHEN @PublishAt IS NULL OR @PublishAt < @Now THEN @Now ELSE @PublishAt END;

            DECLARE @Refusal int =
                CASE WHEN @Status IS NULL THEN -1
                     -- publish: a Draft, or a Scheduled job (published, not yet live, not closed)
                     WHEN @ActionId = 6 AND NOT (@Status = 1 OR (@Status = 2 AND @OldPublishAt > @Now AND @OldClosing >= @Today)) THEN -4
                     WHEN @ActionId = 6 AND (@OldClosing < @Today OR @OldClosing < CAST(@PublishAt AS date)) THEN -5
                     -- close: a Scheduled or Open job
                     WHEN @ActionId = 7 AND NOT (@Status = 2 AND @OldClosing >= @Today) THEN -4
                     -- reopen: a Closed job (by hand or by its date), with a new closing date not passed
                     WHEN @ActionId = 8 AND NOT (@Status = 3 OR (@Status = 2 AND @OldClosing < @Today)) THEN -4
                     WHEN @ActionId = 8 AND (@ClosingDate IS NULL OR @ClosingDate < @Today) THEN -5
                     -- publish and reopen make the job live: the hiring unit must still be the poster's (a sponsorship may have ended) and the category active
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId) THEN -3
                     WHEN @ActionId IN (6, 8) AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
                END;
            IF @Refusal IS NOT NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT @Refusal AS Result;
                RETURN;
            END

            UPDATE JobPortal.Job
            SET Status = CASE WHEN @ActionId = 7 THEN 3 ELSE 2 END,
                PublishAt = CASE WHEN @ActionId = 6 THEN @PublishAt ELSE PublishAt END,
                ClosedAt = CASE WHEN @ActionId = 7 THEN @Now END,
                ClosingDate = CASE WHEN @ActionId = 8 THEN @ClosingDate ELSE ClosingDate END,
                UpdatedBy = @AccountId, UpdatedAt = @Now
            WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9        -- duplicate as a new Draft with its form (unlocked), without files
    BEGIN
        DECLARE @QuestionMap TABLE (OldId int NOT NULL PRIMARY KEY, NewId int NOT NULL);
        SELECT @JobHiringKind = HiringKind, @JobHiringId = HiringId, @JobCategoryId = CategoryId
        FROM JobPortal.Job
        WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
        SELECT @HiringName = HiringName FROM JobPortal.fn_PosterHiringUnit(@AccountId) WHERE HiringKind = @JobHiringKind AND HiringId = @JobHiringId;
        DECLARE @CopyRefusal int =
            CASE WHEN @JobHiringKind IS NULL THEN -1
                 WHEN @HiringName IS NULL THEN -3        -- the copy may only hire for a unit the poster may still act for
                 WHEN NOT EXISTS (SELECT 1 FROM dbo.InstitutionRoleCategory WHERE Id = @JobCategoryId AND IsActive = 1) THEN -6
            END;
        IF @CopyRefusal IS NOT NULL
        BEGIN
            SELECT @CopyRefusal AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                   CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                                       Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                                       Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                                       ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, CreatedBy)
            SELECT OwnerKind, OwnerId, HiringKind, HiringId, @HiringName, CuriaOffice, Title, CategoryId, EmploymentTypeId, Openings, AboutRole,
                   Responsibilities, RequiredQualifications, PreferredQualifications, Benefits, ExperienceLevelId, EducationLevelId, WorkplaceTypeId,
                   Location, SalaryFrom, SalaryTo, CurrencyCode, SalaryPer, ShowSalary, StartDate, ClosingDate, ContactName, ContactEmail,
                   ContactPhone, ApplyMethod, ApplyUrl, ResumeMode, CoverLetterMode, @AccountId
            FROM JobPortal.Job
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS CoverFileName, CAST(NULL AS nvarchar(100)) AS DescriptionFileName,
                       CAST(NULL AS nvarchar(150)) AS DescriptionFileTitle;
                RETURN;
            END

            SET @NewId = SCOPE_IDENTITY();
            INSERT INTO JobPortal.JobSkill (JobId, SkillId, SortOrder) SELECT @NewId, SkillId, SortOrder FROM JobPortal.JobSkill WHERE JobId = @Id;
            INSERT INTO JobPortal.JobLanguage (JobId, SortOrder, Name) SELECT @NewId, SortOrder, Name FROM JobPortal.JobLanguage WHERE JobId = @Id;
            INSERT INTO JobPortal.JobRequirement (JobId, SortOrder, Text) SELECT @NewId, SortOrder, Text FROM JobPortal.JobRequirement WHERE JobId = @Id;
            -- the application form (JP1b): the questions, then their options through the old-to-new question map; FormLockedAt stays NULL on the copy
            MERGE INTO JobPortal.JobQuestion AS t
            USING (SELECT Id, SortOrder, Kind, Text, HelpText, IsRequired FROM JobPortal.JobQuestion WHERE JobId = @Id) AS s
            ON 1 = 0
            WHEN NOT MATCHED THEN INSERT (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@NewId, s.SortOrder, s.Kind, s.Text, s.HelpText, s.IsRequired)
            OUTPUT s.Id, inserted.Id INTO @QuestionMap (OldId, NewId);
            INSERT INTO JobPortal.JobQuestionOption (QuestionId, SortOrder, Text, IsScreenOut)
            SELECT m.NewId, o.SortOrder, o.Text, o.IsScreenOut FROM JobPortal.JobQuestionOption AS o JOIN @QuestionMap AS m ON m.OldId = o.QuestionId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CoverFileName, DescriptionFileName, DescriptionFileTitle FROM JobPortal.Job WHERE Id = @Id;
    END
    ELSE IF @ActionId IN (10, 11)        -- 10 cover photo, 11 job-description file
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @OldFile = CASE WHEN @ActionId = 10 THEN CoverFileName ELSE DescriptionFileName END, @Status = Status, @OldClosing = ClosingDate
            FROM JobPortal.Job WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND OwnerKind = @UnitKind AND OwnerId = @UnitId AND IsDeleted = 0;
            IF @Status IS NULL OR @Status = 3 OR (@Status = 2 AND @OldClosing < @Today)        -- a Closed job (by hand or by its date) keeps its files
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT CASE WHEN @Status IS NULL THEN -1 ELSE -4 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            IF @ActionId = 10
                UPDATE JobPortal.Job SET CoverFileName = @FileName, UpdatedBy = @AccountId, UpdatedAt = @Now WHERE Id = @Id;
            ELSE
                UPDATE JobPortal.Job SET DescriptionFileName = @FileName, DescriptionFileTitle = CASE WHEN @FileName IS NULL THEN NULL ELSE @FileTitle END,
                                         UpdatedBy = @AccountId, UpdatedAt = @Now
                WHERE Id = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 12        -- the options of the job form
    BEGIN
        SELECT HiringKind, HiringId, HiringName, DefaultLocation FROM JobPortal.fn_PosterHiringUnit(@AccountId) ORDER BY SortGroup, HiringName, HiringId;
        SELECT Id, Name FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY SortOrder, Name;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EmploymentType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.WorkplaceType ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.ExperienceLevel ORDER BY SortOrder;
        SELECT CAST(Id AS int) AS Id, Name FROM JobPortal.EducationLevel ORDER BY SortOrder;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Job_Manage: unknown @ActionId.', 1;
END
GO

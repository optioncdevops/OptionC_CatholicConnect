-- 695_JobPortal_ApplicationForm_ReviewFixes.sql
-- Job Portal, phase JP1b security review fixes (2026-12-04, .claude/phases/JobPortal/phase-1b-application-forms/; findings S1 and S3). 694 is applied and is not
-- edited: this script re-creates, from the current 694 text, the two functions and the two procedures it changes. Names, parameters, ActionIds, result codes and
-- result shapes are unchanged; fn_FormQuestionsInvalid and usp_Job_Manage are not touched (they read the re-created functions).
--
--   JobPortal.fn_FormQuestion, fn_FormQuestionOption   the question, help and option texts are trimmed of tab (9), line feed (10), carriage return (13) and
--                                  space, not of spaces only; the API trims the same four characters before it sends the set (ConversionHelper.TrimSqlWhitespace)
--   JobPortal.usp_JobForm_Manage   action 2 (DefaultNumber.Two): a @Questions longer than @QuestionsMaxLength (600,000 characters) is refused with -6 before
--                                  any OPENJSON (S1: an oversized set no longer costs a parse); action 1 unchanged
--   JobPortal.usp_FormTemplate_Manage   actions 1 and 2 (DefaultNumber.One, DefaultNumber.Two): the same length refusal (-6); the name is trimmed of the same
--                                  four characters; actions 3, 4 and 5 unchanged
--
-- The limit: the largest valid form is 20 questions of 300 + 500 characters and 20 x 20 options of 150 characters, about 76,000 characters of text. Written by
-- System.Text.Json, which escapes a non-ASCII character as a 6-character escape sequence, with the property names, it stays under 500,000 characters;
-- 600,000 leaves room and still bounds the work. The length is read with DATALENGTH (bytes / 2), which does not scan the text.
--
-- ActionIds (unchanged, ascending, no gap): usp_JobForm_Manage 1 get, 2 save; usp_FormTemplate_Manage 1 insert, 2 update, 3 delete, 4 get, 5 list; any other
-- value THROW 50001. Result codes (unchanged): -1 not found, -2 not a Poster, -4 Closed, -6 invalid set (now also: too long), -7 locked, -8 name taken, 1 done.
-- Indexes: none added or changed (694 created them). Check script: Source/Tests/Database/JobPortal/phase-1b-application-forms/db-test-695-review-fixes.sql.
-- Depends on: 694_JobPortal_ApplicationForm.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the questions of a JSON question set: Position 0, 1, 2 ... (array order); a set that is not a JSON array reads as empty (fn_FormQuestionsInvalid refuses it);
-- texts trimmed of tab, line feed, carriage return and space (695: the same characters the API trims)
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
           TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM q.Text) AS Text,
           NULLIF(TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM q.HelpText), N'') AS HelpText,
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
           CASE WHEN q.Kind = 3 THEN CASE WHEN o.[key] = N'0' THEN N'Yes' ELSE N'No' END ELSE TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM x.Text) END AS Text,
           ISNULL(TRY_CONVERT(bit, x.IsScreenOutText), 0) AS IsScreenOut
    FROM JobPortal.fn_FormQuestion(@Questions) AS q
    CROSS APPLY OPENJSON(ISNULL(q.Options, N'[]')) AS o
    OUTER APPLY OPENJSON(CASE WHEN o.type = 5 THEN o.value ELSE N'{}' END)
        WITH (IdText nvarchar(max) N'$.Id', Text nvarchar(max) N'$.Text', IsScreenOutText nvarchar(max) N'$.IsScreenOut') AS x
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
            @QuestionsMaxLength int = 600000,        -- characters of @Questions: far above the largest valid form (695), refused before any OPENJSON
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

        IF DATALENGTH(@Questions) / 2 > @QuestionsMaxLength
            SET @Invalid = 1;        -- too long to be a valid form: refused without parsing it
        ELSE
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

    DECLARE @UnitKind tinyint, @UnitId int, @TemplateId int, @Invalid bit, @Refusal int, @Now datetime2(3) = SYSUTCDATETIME(),
            @QuestionsMaxLength int = 600000;        -- characters of @Questions: far above the largest valid form (695), refused before any OPENJSON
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

        SET @Name = TRIM(NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ' FROM @Name);
        IF DATALENGTH(@Questions) / 2 > @QuestionsMaxLength OR LEN(ISNULL(@Name, N'')) = 0 OR ISNULL(@ResumeMode, 0) NOT BETWEEN 1 AND 3
           OR ISNULL(@CoverLetterMode, 0) NOT BETWEEN 1 AND 3
            SET @Invalid = 1;        -- a too long set is refused without parsing it
        ELSE
            SELECT @Invalid = Invalid FROM JobPortal.fn_FormQuestionsInvalid(@Questions);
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

-- The answers to the surveys of the Parish portal and their results (Doc/Migration/ParishPortal/MAPPING.md row 12.2, phase 12 step B, decision P71). Replaces
-- the legacy Parish.SaveSurveyAnswerData (one answer set per user in a lifetime, the answers as three comma lists split in a WHILE loop) and
-- [Parish].[GetSurveyQuestions] / [SaveSurveyAnswer] (anonymous controller, the user and parish ids from the browser); the legacy had no results page.
--
-- Tables
--   Parish.SurveyResponse          one user's answers to one survey (one per user and survey: UX_SurveyResponse_User), when they were sent; never changed.
--   Parish.SurveyAnswer            one answer of a response: an option of a choice question (one row per chosen option) or the text of a text question
--                                  (at most 1000 characters); one row per response, question and option (a text answer has no option: one per question).
--   Parish.SurveyAnswerType        the table type of the answers of one save (QuestionId, OptionId, AnswerText).
--
-- Parish.usp_SurveyResponse_Manage, @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = open surveys (DefaultNumber.One)  one page of the active surveys of the parish with at least one live question (search: prefix of the name; by name),
--                                     with the caller's answered flag and date, then the count
--   2 = form (Two)                    three result sets: the open survey with the caller's answered flag, its live questions by order, their live options by
--                                     order; the three result sets are empty when the survey is not open (a reader needs every set)
--   3 = save (Three)                  Result: the new response Id, or 0 the survey is not open, -99 the caller answered it already, -6 the answers do not fit
--                                     the questions (a question not of the survey, an option not of its question, a text on a choice question or an option on
--                                     a text question, an empty text, a repeated row, two options on a single choice question), -7 a required question has
--                                     no answer, -8 no answer at all
--   4 = results (Four)                three result sets: the survey with its response count, its live questions with the number of responses that answered
--                                     each, the options of those questions (live, or removed but chosen) with the times each was chosen; no result set when
--                                     the survey is not a live one of the parish, they are empty (the Survey right, feature 87)
--   5 = text answers (Five)           one page of the text answers of one live question of a survey of the parish, the latest first, then the count
-- Parish.usp_Survey_Manage is re-created from script 102 with the response count of each survey on actions 4 and 5 (nothing else changes).
-- Depends on: 102_Parish_Survey.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_SurveyResponse_User (the once rule, the answered flag, the response count), UX_SurveyAnswer_Option (one row per response, question and
--   option), IX_SurveyAnswer_Question (QuestionId, OptionId, Id: the answer and option counts, the text answers of a question, the latest first).
-- Plan check (2026-11-14, one survey of three questions with 100,002 responses and 333,340 answers inserted and rolled back, check_103): the results
--   (action 4) 3 + 312 reads for the survey, 2,739 for the answer counts, 663 + 2 for the option counts (452 ms); text answers page 1 3 + 30 + 20 reads and
--   605 for the count, page 5,000 306 + 30 + 20 and 605 (163 ms); the open surveys and a save under 10 reads per table; the survey list with the
--   response counts 319 reads. The first version paged the text answers after the join (page 5,000: 103,129 reads of SurveyResponse) and keyed
--   IX_SurveyAnswer_Question on (QuestionId, Id), and answered no result set at all for a closed or unknown survey (Dapper's reader then fails);
--   revised the same day, before any other use.
-- Row checks (check_103): a save; once per user (-99); a missing required answer (-7); two options on a single choice, an option of another question, a
--   text on a choice question, a blank text (-6); no answer (-8); a closed survey, another parish, a survey without questions (0); the text trimmed; the
--   open list with the answered flag; the form; the results with a removed option still counted; the text answers; nothing for another parish.

IF OBJECT_ID(N'Parish.SurveyResponse', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SurveyResponse
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        SurveyId    int          NOT NULL,
        UserId      int          NOT NULL,
        SubmittedAt datetime2(3) NOT NULL CONSTRAINT DF_SurveyResponse_SubmittedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_SurveyResponse PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyResponse_Survey FOREIGN KEY (SurveyId) REFERENCES Parish.Survey (Id),
        CONSTRAINT FK_SurveyResponse_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id)
    );
    CREATE UNIQUE INDEX UX_SurveyResponse_User ON Parish.SurveyResponse (SurveyId, UserId) INCLUDE (SubmittedAt);
END
GO

IF OBJECT_ID(N'Parish.SurveyAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SurveyAnswer
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        ResponseId int            NOT NULL,
        QuestionId int            NOT NULL,
        OptionId   int            NULL,
        AnswerText nvarchar(1000) NULL,
        CONSTRAINT PK_SurveyAnswer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyAnswer_SurveyResponse FOREIGN KEY (ResponseId) REFERENCES Parish.SurveyResponse (Id),
        CONSTRAINT FK_SurveyAnswer_SurveyQuestion FOREIGN KEY (QuestionId) REFERENCES Parish.SurveyQuestion (Id),
        CONSTRAINT FK_SurveyAnswer_SurveyQuestionOption FOREIGN KEY (OptionId) REFERENCES Parish.SurveyQuestionOption (Id),
        CONSTRAINT CK_SurveyAnswer_OptionOrText CHECK ((OptionId IS NULL AND AnswerText IS NOT NULL) OR (OptionId IS NOT NULL AND AnswerText IS NULL))
    );
    CREATE UNIQUE INDEX UX_SurveyAnswer_Option ON Parish.SurveyAnswer (ResponseId, QuestionId, OptionId);
END
GO

-- The answers by question and option (the option counts; the text answers have no option, the latest first). The first version of this script keyed the index
-- on (QuestionId, Id); a database that has that shape gets the new one.
IF NOT EXISTS (SELECT 1 FROM sys.indexes AS i
                    INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                    INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE i.object_id = OBJECT_ID(N'Parish.SurveyAnswer') AND i.name = N'IX_SurveyAnswer_Question' AND ic.key_ordinal = 2 AND c.name = N'OptionId')
BEGIN
    DROP INDEX IF EXISTS IX_SurveyAnswer_Question ON Parish.SurveyAnswer;
    CREATE INDEX IX_SurveyAnswer_Question ON Parish.SurveyAnswer (QuestionId, OptionId, Id) INCLUDE (ResponseId, AnswerText);
END
GO

IF TYPE_ID(N'Parish.SurveyAnswerType') IS NULL
    CREATE TYPE Parish.SurveyAnswerType AS TABLE (QuestionId int NOT NULL, OptionId int NULL, AnswerText nvarchar(1000) NULL);
GO

CREATE OR ALTER PROCEDURE Parish.usp_Survey_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @Description    nvarchar(500) = NULL,
    @IsActive       bit           = 1,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Survey WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.Survey (ParishId, Name, Description, IsActive, CreatedBy) VALUES (@ParishId, @Name, @Description, @IsActive, @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.Survey
        SET Name = @Name, Description = @Description, IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.SurveyQuestion SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SurveyId = @Id AND IsDeleted = 0;
            UPDATE Parish.Survey SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.Id, s.Name, s.Description, s.IsActive, s.CreatedAt,
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount,
               (SELECT COUNT(1) FROM Parish.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount
        FROM Parish.Survey AS s
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@Like IS NULL OR s.Name LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN s.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN s.IsActive END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN s.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 1 THEN s.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN s.Name END DESC,
                 s.Name ASC,
                 s.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.Name, s.Description, s.IsActive, s.CreatedAt,
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount,
               (SELECT COUNT(1) FROM Parish.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount
        FROM @Page AS pg
             INNER JOIN Parish.Survey AS s ON s.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@Like IS NULL OR s.Name LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Survey_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SurveyResponse_Manage
    @ActionId   int,
    @ParishId   int,
    @UserId     int                     = NULL,
    @SurveyId   int                     = NULL,
    @QuestionId int                     = NULL,
    @PageNumber int                     = 1,
    @PageSize   int                     = 10,
    @Search     nvarchar(100)           = NULL,
    @Answers    Parish.SurveyAnswerType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TextType tinyint = 1, @SingleType tinyint = 2;

    IF @ActionId = 1
    BEGIN
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsActive = 1
          AND (@Like IS NULL OR s.Name LIKE @Like)
          AND EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0)
        ORDER BY s.Name, s.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.Name, s.Description,
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount,
               CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS Answered, r.SubmittedAt
        FROM @Page AS pg
             INNER JOIN Parish.Survey AS s ON s.Id = pg.Id
             LEFT JOIN Parish.SurveyResponse AS r ON r.SurveyId = s.Id AND r.UserId = @UserId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsActive = 1
          AND (@Like IS NULL OR s.Name LIKE @Like)
          AND EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The form and the save need an open survey: a live, active survey of the parish with at least one live question.
    DECLARE @Open bit = CASE WHEN @ActionId IN (2, 3)
                                  AND EXISTS (SELECT 1 FROM Parish.Survey AS s
                                              WHERE s.Id = @SurveyId AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsActive = 1
                                                AND EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0))
                             THEN 1 ELSE 0 END;

    IF @ActionId = 3 AND @Open = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT s.Id, s.Name, s.Description, CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS Answered, r.SubmittedAt
        FROM Parish.Survey AS s
             LEFT JOIN Parish.SurveyResponse AS r ON r.SurveyId = s.Id AND r.UserId = @UserId
        WHERE s.Id = @SurveyId AND @Open = 1;

        SELECT q.Id, q.QuestionText, q.FieldType, q.IsRequired, q.SortOrder
        FROM Parish.SurveyQuestion AS q
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND @Open = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT o.Id, o.QuestionId, o.OptionText, o.SortOrder
        FROM Parish.SurveyQuestionOption AS o
             INNER JOIN Parish.SurveyQuestion AS q ON q.Id = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND o.IsDeleted = 0 AND @Open = 1
        ORDER BY o.QuestionId, o.SortOrder, o.Id;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.SurveyResponse WITH (UPDLOCK, HOLDLOCK) WHERE SurveyId = @SurveyId AND UserId = @UserId)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Answers)
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        DECLARE @Live TABLE (Id int PRIMARY KEY, FieldType tinyint NOT NULL, IsRequired bit NOT NULL);
        INSERT INTO @Live (Id, FieldType, IsRequired)
        SELECT q.Id, q.FieldType, q.IsRequired FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0;

        IF EXISTS (SELECT 1
                   FROM @Answers AS a
                        LEFT JOIN @Live AS q ON q.Id = a.QuestionId
                        LEFT JOIN Parish.SurveyQuestionOption AS o ON o.Id = a.OptionId AND o.QuestionId = a.QuestionId AND o.IsDeleted = 0
                   WHERE q.Id IS NULL
                      OR (q.FieldType = @TextType AND (a.OptionId IS NOT NULL OR NULLIF(LTRIM(RTRIM(a.AnswerText)), N'') IS NULL))
                      OR (q.FieldType <> @TextType AND (a.AnswerText IS NOT NULL OR o.Id IS NULL)))
           OR EXISTS (SELECT 1 FROM @Answers GROUP BY QuestionId, OptionId HAVING COUNT(1) > 1)
           OR EXISTS (SELECT 1 FROM @Answers AS a INNER JOIN @Live AS q ON q.Id = a.QuestionId
                      WHERE q.FieldType IN (@TextType, @SingleType) GROUP BY a.QuestionId HAVING COUNT(1) > 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Live AS q WHERE q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.QuestionId = q.Id))
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        DECLARE @ResponseId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.SurveyResponse (SurveyId, UserId) VALUES (@SurveyId, @UserId);
            SET @ResponseId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.SurveyAnswer (ResponseId, QuestionId, OptionId, AnswerText)
            SELECT @ResponseId, a.QuestionId, a.OptionId, CASE WHEN a.OptionId IS NULL THEN LTRIM(RTRIM(a.AnswerText)) END
            FROM @Answers AS a;

            COMMIT TRANSACTION;
            SELECT @ResponseId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        -- Every result set is answered, empty when the survey is not a live one of the parish.
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @SurveyId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

        SELECT s.Id, s.Name, s.Description, s.IsActive,
               (SELECT COUNT(1) FROM Parish.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount
        FROM Parish.Survey AS s
        WHERE s.Id = @SurveyId AND @Found = 1;

        SELECT q.Id, q.QuestionText, q.FieldType, q.IsRequired, q.SortOrder,
               (SELECT COUNT(DISTINCT a.ResponseId) FROM Parish.SurveyAnswer AS a WHERE a.QuestionId = q.Id) AS AnswerCount
        FROM Parish.SurveyQuestion AS q
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND @Found = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT o.Id, o.QuestionId, o.OptionText, o.SortOrder, o.IsDeleted AS IsRemoved,
               (SELECT COUNT(1) FROM Parish.SurveyAnswer AS a WHERE a.QuestionId = o.QuestionId AND a.OptionId = o.Id) AS AnswerCount
        FROM Parish.SurveyQuestionOption AS o
             INNER JOIN Parish.SurveyQuestion AS q ON q.Id = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND @Found = 1
          AND (o.IsDeleted = 0 OR EXISTS (SELECT 1 FROM Parish.SurveyAnswer AS a WHERE a.QuestionId = o.QuestionId AND a.OptionId = o.Id))
        ORDER BY o.QuestionId, o.IsDeleted, o.SortOrder, o.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q INNER JOIN Parish.Survey AS s ON s.Id = q.SurveyId
                       WHERE q.Id = @QuestionId AND q.IsDeleted = 0 AND s.ParishId = @ParishId AND s.IsDeleted = 0)
        BEGIN
            SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(1000)) AS AnswerText, CAST(NULL AS datetime2(3)) AS SubmittedAt WHERE 1 = 0;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        -- The page is chosen on the narrow index first; only its rows are joined to their response.
        DECLARE @TextPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @TextPage (Id)
        SELECT a.Id
        FROM Parish.SurveyAnswer AS a
        WHERE a.QuestionId = @QuestionId AND a.OptionId IS NULL
        ORDER BY a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT a.Id, a.AnswerText, r.SubmittedAt
        FROM @TextPage AS pg
             INNER JOIN Parish.SurveyAnswer AS a ON a.Id = pg.Id
             INNER JOIN Parish.SurveyResponse AS r ON r.Id = a.ResponseId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM Parish.SurveyAnswer WHERE QuestionId = @QuestionId AND OptionId IS NULL;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SurveyResponse_Manage: unknown @ActionId.', 1;
END
GO

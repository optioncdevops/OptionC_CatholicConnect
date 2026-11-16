-- The surveys of the Parish portal and their questions (Doc/Migration/ParishPortal/MAPPING.md row 12.1, phase 12 step A, decision P70). Replaces the legacy
-- Parish.Survey_Category, Parish.Survey_Questions (the options as a comma list), Parish.Survey_FieldTypes and [Parish].[ManageSurveyCategoryDetails],
-- [ManageSurveyQuestionDetails], [GetSurveyDetails], [GetSurveySupportDatabyId] (anonymous controller, the parish id from the browser, a transaction opened
-- for a read and never rolled back, the delete of a category leaving its questions active, the question text unique per parish).
--
-- Tables
--   Parish.Survey                  one survey of a parish (the legacy survey category): the name unique per parish among the live rows, the description, the
--                                  active flag; soft delete, audit.
--   Parish.SurveyQuestion          a question of one survey: the text unique within the survey among the live rows, the field type (1 Text, 2 Single Choice,
--                                  3 Multiple Choice: the legacy Survey_FieldTypes), required, the order; soft delete, audit.
--   Parish.SurveyQuestionOption    an option of a choice question (at most 50 characters, unique within the question among the live rows, ordered); an option
--                                  removed by an edit is soft deleted, so the answers of step B keep it.
--   Parish.SurveyOptionType        the table type of the options of one save (SortOrder, OptionText).
--
-- Parish.usp_Survey_Manage, @ActionId in ascending order with no gaps; @ParishId and @UserId are the token's:
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 the parish is gone, -99 the name exists in the parish
--   2 = update (Two)                  Result: 1, 0 not a live survey of the parish, -99 (the row itself excluded)
--   3 = delete (Three)                soft delete of the survey and its questions in one transaction; Result: 1, 0
--   4 = get by id (Four)              the survey with its live question count, or no row
--   5 = list (Five)                   one page (search: prefix of the name; sort name (default) / status / createdAt) with the live question count, then the count
-- Parish.usp_SurveyQuestion_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                  Result: the new Id, or 0 the survey is not a live survey of the parish, -6 the options do not fit the field type (a choice
--                                     question needs at least two options, a text question none; an option empty, longer than 50 or repeated), -99 the text
--                                     exists in the survey. The order is the next of the survey when @SortOrder is NULL
--   2 = update (Two)                  Result: 1, 0, -6, -99; the options are matched by their text: a kept text keeps its row (and its answers), a new text is
--                                     added, a removed text is soft deleted; the order of the options is the order sent
--   3 = delete (Three)                soft delete; Result: 1, 0
--   4 = get by id (Four)              two result sets: the question, then its live options by order; no row when not of a live survey of the parish
--   5 = list (Five)                   the live questions of one live survey of the parish by order, with the option texts joined; no row for another parish
-- Depends on: 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Survey_Name and IX_Survey_List (the name rule, the list and the count), UX_SurveyQuestion_Text and IX_SurveyQuestion_SurveyId (the text rule,
--   the list, the counts and the cascade), UX_SurveyQuestionOption_Text (the option rule and the reads by question).
-- Plan check (2026-11-14, 100,000 surveys of one parish with 300,000 questions inserted and rolled back, check_102): page 1 by name 3 reads plus 30 for the
--   question counts and 553 for the total count (474 ms with the first compile); a prefix search 3 + 30 + 5; page 5,000 by createdAt 882 + 30 + 553 (181 ms).
-- Row checks (check_102): the name rule per parish, a choice question with two options, the option rules (-6: one option, options on a text question, a
--   repeated option), the text rule (-99), a survey of another parish (0), the next order, an edit keeping the id of a kept option and soft-deleting a removed
--   one, the get and the list (none for another parish), the delete of a survey with its questions.

IF OBJECT_ID(N'Parish.Survey', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Survey
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NOT NULL,
        Name        nvarchar(100) NOT NULL,
        Description nvarchar(500) NULL,
        IsActive    bit           NOT NULL CONSTRAINT DF_Survey_IsActive DEFAULT (1),
        IsDeleted   bit           NOT NULL CONSTRAINT DF_Survey_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_Survey_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_Survey PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Survey_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Survey_Name ON Parish.Survey (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_Survey_List ON Parish.Survey (ParishId, Name, Id) INCLUDE (IsActive, CreatedAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.SurveyQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SurveyQuestion
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        SurveyId     int           NOT NULL,
        QuestionText nvarchar(200) NOT NULL,
        FieldType    tinyint       NOT NULL,
        IsRequired   bit           NOT NULL CONSTRAINT DF_SurveyQuestion_IsRequired DEFAULT (0),
        SortOrder    int           NOT NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_SurveyQuestion_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_SurveyQuestion_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_SurveyQuestion PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyQuestion_Survey FOREIGN KEY (SurveyId) REFERENCES Parish.Survey (Id),
        CONSTRAINT CK_SurveyQuestion_FieldType CHECK (FieldType IN (1, 2, 3))
    );
    CREATE UNIQUE INDEX UX_SurveyQuestion_Text ON Parish.SurveyQuestion (SurveyId, QuestionText) WHERE IsDeleted = 0;
    CREATE INDEX IX_SurveyQuestion_SurveyId ON Parish.SurveyQuestion (SurveyId, SortOrder, Id) INCLUDE (QuestionText, FieldType, IsRequired) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.SurveyQuestionOption', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SurveyQuestionOption
    (
        Id         int          IDENTITY (1, 1) NOT NULL,
        QuestionId int          NOT NULL,
        OptionText nvarchar(50) NOT NULL,
        SortOrder  int          NOT NULL,
        IsDeleted  bit          NOT NULL CONSTRAINT DF_SurveyQuestionOption_IsDeleted DEFAULT (0),
        CONSTRAINT PK_SurveyQuestionOption PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SurveyQuestionOption_SurveyQuestion FOREIGN KEY (QuestionId) REFERENCES Parish.SurveyQuestion (Id)
    );
    CREATE UNIQUE INDEX UX_SurveyQuestionOption_Text ON Parish.SurveyQuestionOption (QuestionId, OptionText) INCLUDE (SortOrder) WHERE IsDeleted = 0;
END
GO

IF TYPE_ID(N'Parish.SurveyOptionType') IS NULL
    CREATE TYPE Parish.SurveyOptionType AS TABLE (SortOrder int NOT NULL PRIMARY KEY, OptionText nvarchar(50) NOT NULL);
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
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount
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
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount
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

CREATE OR ALTER PROCEDURE Parish.usp_SurveyQuestion_Manage
    @ActionId     int,
    @ParishId     int,
    @UserId       int                     = NULL,
    @SurveyId     int                     = NULL,
    @Id           int                     = NULL,
    @QuestionText nvarchar(200)           = NULL,
    @FieldType    tinyint                 = NULL,
    @IsRequired   bit                     = 0,
    @SortOrder    int                     = NULL,
    @Options      Parish.SurveyOptionType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TextType tinyint = 1;

    IF @ActionId IN (2, 3, 4)
    BEGIN
        -- The row must be a live question of a live survey of the parish; its survey is taken from the row, never from the request.
        SELECT @SurveyId = q.SurveyId
        FROM Parish.SurveyQuestion AS q
             INNER JOIN Parish.Survey AS s ON s.Id = q.SurveyId
        WHERE q.Id = @Id AND q.IsDeleted = 0 AND s.ParishId = @ParishId AND s.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @SurveyId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DECLARE @OptionCount int = (SELECT COUNT(1) FROM @Options);
        IF (@FieldType = @TextType AND @OptionCount > 0)
           OR (@FieldType <> @TextType AND @OptionCount < 2)
           OR EXISTS (SELECT 1 FROM @Options WHERE LTRIM(RTRIM(OptionText)) = N'')
           OR (SELECT COUNT(DISTINCT OptionText) FROM @Options) <> @OptionCount
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.SurveyQuestion WITH (UPDLOCK, HOLDLOCK)
                   WHERE SurveyId = @SurveyId AND QuestionText = @QuestionText AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                SET @SortOrder = COALESCE(@SortOrder, (SELECT MAX(SortOrder) FROM Parish.SurveyQuestion WHERE SurveyId = @SurveyId AND IsDeleted = 0) + 1, 1);
                INSERT INTO Parish.SurveyQuestion (SurveyId, QuestionText, FieldType, IsRequired, SortOrder, CreatedBy)
                VALUES (@SurveyId, @QuestionText, @FieldType, @IsRequired, @SortOrder, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.SurveyQuestion
                SET QuestionText = @QuestionText, FieldType = @FieldType, IsRequired = @IsRequired, SortOrder = COALESCE(@SortOrder, SortOrder),
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

                -- A removed option is soft deleted (its answers keep it); a kept one takes its new order.
                UPDATE o
                SET o.IsDeleted = CASE WHEN n.OptionText IS NULL THEN 1 ELSE 0 END, o.SortOrder = COALESCE(n.SortOrder, o.SortOrder)
                FROM Parish.SurveyQuestionOption AS o
                     LEFT JOIN @Options AS n ON n.OptionText = o.OptionText
                WHERE o.QuestionId = @Id AND o.IsDeleted = 0;
            END

            INSERT INTO Parish.SurveyQuestionOption (QuestionId, OptionText, SortOrder)
            SELECT @Id, n.OptionText, n.SortOrder
            FROM @Options AS n
            WHERE NOT EXISTS (SELECT 1 FROM Parish.SurveyQuestionOption AS o WHERE o.QuestionId = @Id AND o.OptionText = n.OptionText AND o.IsDeleted = 0);

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.SurveyQuestion SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT q.Id, q.SurveyId, q.QuestionText, q.FieldType, q.IsRequired, q.SortOrder
        FROM Parish.SurveyQuestion AS q
        WHERE q.Id = @Id;

        SELECT o.Id, o.OptionText, o.SortOrder
        FROM Parish.SurveyQuestionOption AS o
        WHERE o.QuestionId = @Id AND o.IsDeleted = 0
        ORDER BY o.SortOrder, o.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT q.Id, q.SurveyId, q.QuestionText, q.FieldType, q.IsRequired, q.SortOrder,
               (SELECT STRING_AGG(o.OptionText, N', ') WITHIN GROUP (ORDER BY o.SortOrder, o.Id)
                FROM Parish.SurveyQuestionOption AS o
                WHERE o.QuestionId = q.Id AND o.IsDeleted = 0) AS Options
        FROM Parish.SurveyQuestion AS q
             INNER JOIN Parish.Survey AS s ON s.Id = q.SurveyId
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND s.ParishId = @ParishId AND s.IsDeleted = 0
        ORDER BY q.SortOrder, q.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SurveyQuestion_Manage: unknown @ActionId.', 1;
END
GO

-- dbo.usp_Survey_Manage version 4: the survey card lists and the Event Evaluations grid are searched on every column they show, not only the start of the title or the event name.
-- ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (same as 114 and 136).
-- ActionId 5 (survey list of one tab): @Search now matches, anywhere in the text and in any case, every column the grid shows: Survey Title, Event (Default Survey when none), Audience, Status, Questions, Responses and Created.
-- ActionId 13 (Event Evaluations grid): @Search now matches the event name, the start as the grid shows it (date and time, local to the event's time zone), the number of evaluations,
-- and My Evaluation (Not Yet, or the UTC date and time it was done). The wildcards of the typed text are escaped, so a typed % or _ or [ is an ordinary character. The page and the
-- count use the same predicate, so the total always matches the rows. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 136.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could). Both lists stay bounded by the organisation (OrgId) and IsDeleted first; the evaluation count and
-- My Evaluation subqueries are evaluated only when a search text is typed. Check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 136_dbo_Survey_EvaluationsCompleted_LegacyED.sql. Safe to run more than once. Run with sqlcmd -I.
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

    DECLARE @Pattern nvarchar(300) = NULL;
    DECLARE @Found bit = 0, @NewId int, @Count int, @Previous nvarchar(260), @CurrentEvent int, @CurrentAudience tinyint, @HasResponses bit = 0,
            @ResponseId int, @IsUpdate bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    -- The question structure of a save (actions 1 and 2): one row per question and option, the array position is the order.
    DECLARE @Q TABLE (QKey int NOT NULL PRIMARY KEY, QId int NULL, Text nvarchar(400) COLLATE DATABASE_DEFAULT NULL, QuestionType tinyint NULL, IsRequired bit NULL);
    DECLARE @NewQ TABLE (QKey int NOT NULL PRIMARY KEY, NewId int NOT NULL);
    DECLARE @O TABLE (QKey int NOT NULL, OKey int NOT NULL, OId int NULL, Text nvarchar(200) COLLATE DATABASE_DEFAULT NULL, PRIMARY KEY (QKey, OKey));
    DECLARE @A TABLE (QuestionId int NOT NULL, OptionId int NULL, AnswerText nvarchar(max) COLLATE DATABASE_DEFAULT NULL);

    SET @Title = LTRIM(RTRIM(@Title));
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Pattern = CASE WHEN @Search IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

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
              AND (@Pattern IS NULL OR s.Title LIKE @Pattern OR ISNULL(e.Name, N'Default Survey') LIKE @Pattern OR CASE s.Audience WHEN 1 THEN N'Participants' WHEN 3 THEN N'Staff Questionnaire' ELSE N'' END LIKE @Pattern OR CASE s.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Closed' ELSE N'' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR Event.fn_SearchDateText(CAST(s.CreatedAt AS datetime2(0)), 1) LIKE @Pattern)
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
          AND (@Pattern IS NULL OR s.Title LIKE @Pattern OR ISNULL(e.Name, N'Default Survey') LIKE @Pattern OR CASE s.Audience WHEN 1 THEN N'Participants' WHEN 3 THEN N'Staff Questionnaire' ELSE N'' END LIKE @Pattern OR CASE s.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Closed' ELSE N'' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR Event.fn_SearchDateText(CAST(s.CreatedAt AS datetime2(0)), 1) LIKE @Pattern)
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
    ELSE IF @ActionId = 13  -- evaluations: one page of the COMPLETED events of the organisation (legacy: "Completed Events alone will be listed for Evaluation") with their staff evaluation counts, then the total count
    BEGIN
        -- The page of events is cut first (a derived table with OFFSET / FETCH on dbo.Event), then the evaluation counts and the time zone conversion run for the rows of the page only.
        WITH page AS
        (
            SELECT e.Id, e.Name, e.StartsAtUtc, e.TimeZoneId
            FROM dbo.Event AS e
            INNER JOIN Event.SupportData AS cs ON cs.Id = e.StatusId AND cs.SystemKey = 1
            WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND (@Pattern IS NULL OR e.Name LIKE @Pattern OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3) AS nvarchar(11)) LIKE @Pattern OR ISNULL(Event.fn_SearchDateText(CAST((SELECT MAX(r.SubmittedAt) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3 AND r.RespondentId = @UserId) AS datetime2(0)), 1), N'Not Yet') LIKE @Pattern)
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
        INNER JOIN Event.SupportData AS cs ON cs.Id = e.StatusId AND cs.SystemKey = 1
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND (@Pattern IS NULL OR e.Name LIKE @Pattern OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3) AS nvarchar(11)) LIKE @Pattern OR ISNULL(Event.fn_SearchDateText(CAST((SELECT MAX(r.SubmittedAt) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3 AND r.RespondentId = @UserId) AS datetime2(0)), 1), N'Not Yet') LIKE @Pattern)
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
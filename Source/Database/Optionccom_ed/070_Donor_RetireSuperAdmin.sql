-- Retires the Donor SuperAdmin role and moves its one remaining right, the default survey, to each organisation's Admin (owner request
-- 2026-11-30, agreed with the project manager: "move super admin stuff to admin"; decision "per organisation"). Before 070 the SuperAdmin
-- kept only the one shared default survey (Survey.SurveyDetails IsDefault = 1, OrgId 0), its report across all organisations and the
-- dashboard counters; the organisation screens and CFR Sync had moved to the Acutis portal (CHMS) on 2026-11-26.
-- Objects (re-created from their latest text, 059 / 006 / 005, with these changes only):
--   Donor.usp_Survey_Manage: an Admin creates (ActionId 1 without an event), edits (2), deletes when unanswered (3), reads (4) and sets the
--       image (9) of his organisation's own default survey (IsDefault = 1, OrgId = the organisation; one per organisation, outcome 5 when it
--       exists); ActionId 7 answers that survey's id (0 when none); ActionId 8 (Default Survey tab) lists the organisation's events answered
--       with a default survey, its own or the shared one (one row per event and survey); ActionId 10 (image read) lets an Admin read his own
--       and the shared default image and a donor the shared one and those of his organisations. Every role-1 path is removed.
--   Donor.usp_SurveyAnswer_Manage: the default survey offered after a donation is the event organisation's own, else the shared one (OrgId 0).
--   Donor.usp_SurveyReport_Manage: an Admin reports on his organisation's own default survey, and on the shared one when his events have
--       answers to it (scoped to his organisation as before); every role-1 path is removed.
--   Donor.usp_Authentication_GetUser and Donor.usp_Authentication_GetAccess: role-1 memberships are dropped before the roles are worked out,
--       so a SuperAdmin account can no longer sign in to Donor (it holds no Admin or Donor membership) and an old SuperAdmin token is refused.
--   Donor.Menu_List: every RoleId 1 row set IsDeleted = 1 (the menu of a role nobody holds any more).
-- ActionIds: unchanged (no new, none removed). The shared default survey (OrgId 0) stays, read only: an organisation without its own keeps
-- offering it. Indexes relied on: as 029 to 032 and 059 (the survey keys); the menu by UX_Menu_List_RoleId_Menu_Id (003).
-- Depends on: 005, 006, 029 to 032, 059. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @Found int, @FoundOrg int, @IsDefault bit, @NewId int = 0, @Previous varchar(100), @OrgDefaultId int;
    DECLARE @Role int = ISNULL(@RoleId, 0);

    -- the organisation's own default survey (070): IsDefault = 1 with the organisation's OrgId; none until its Admin creates one
    SELECT TOP (1) @OrgDefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL AND s.OrgId = @OrgId AND @OrgId > 0
    ORDER BY s.SurveyId;

    -- the caller's survey (2, 3, 4, 9): an Admin's live event survey of his organisation, or his organisation's default survey
    IF @ActionId IN (2, 3, 4, 9)
        SELECT @Found = s.SurveyId, @FoundOrg = s.OrgId, @IsDefault = ISNULL(s.IsDefault, 0)
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
          AND @Role = 2 AND @OrgId > 0 AND s.OrgId = @OrgId
          AND (ISNULL(s.IsDefault, 0) = 0 OR s.SurveyId = @OrgDefaultId);

    IF @ActionId IN (1, 2)
    BEGIN
        CREATE TABLE #Map (RowNo int NOT NULL PRIMARY KEY, QuestionId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                IF @Role = 2 AND @OrgId > 0 AND ISNULL(@EventId, 0) = 0
                BEGIN
                    -- the organisation's default survey: one per organisation (outcome 5 when it exists)
                    IF @OrgDefaultId IS NOT NULL
                       OR EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                  WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL AND s.OrgId = @OrgId)
                        SET @Outcome = 5;
                END
                ELSE IF @Role = 2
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
                ELSE
                    SET @Outcome = 2;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO Survey.SurveyDetails (OrgId, SurveyTitle, ImageName, CreatedBy, CreatedOn, StatusId, IsDeleted, EventId, IsDefault, EMSEventId)
                    VALUES (@OrgId, LTRIM(RTRIM(@SurveyTitle)), NULL, @UserId, GETDATE(), 0, 0,
                            CASE WHEN ISNULL(@EventId, 0) > 0 THEN @EventId ELSE 0 END, CASE WHEN ISNULL(@EventId, 0) > 0 THEN 0 ELSE 1 END, NULL);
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
          AND (@Pattern IS NULL OR s.SurveyTitle LIKE @Pattern OR e.EventName LIKE @Pattern)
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
    ELSE IF @ActionId = 7   -- the organisation's own default survey id (0 when none)
        SELECT CASE WHEN @Role = 2 THEN ISNULL(@OrgDefaultId, 0) ELSE 0 END AS SurveyId;
    ELSE IF @ActionId = 8   -- Default Survey tab: the organisation's events with answers to a default survey (its own, or the shared one before 070)
    BEGIN
        CREATE TABLE #Answered (EventId int NOT NULL, SurveyId int NOT NULL, EventName nvarchar(50) NOT NULL, RespondentCount int NOT NULL,
                                PRIMARY KEY (EventId, SurveyId));

        INSERT INTO #Answered (EventId, SurveyId, EventName, RespondentCount)
        SELECT e.EventId, sd.SurveyId, e.EventName, COUNT(DISTINCT a.DonorId)
        FROM Survey.SurveyDetails AS sd
        INNER JOIN Survey.QuestionDetails AS q ON q.SurveyId = sd.SurveyId
        INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
        INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE sd.IsDefault = 1 AND sd.EMSEventId IS NULL AND (sd.OrgId = @OrgId OR ISNULL(sd.OrgId, 0) = 0)
          AND @Role = 2 AND @OrgId > 0 AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR sd.SurveyTitle LIKE @Pattern)
        GROUP BY e.EventId, sd.SurveyId, e.EventName
        OPTION (RECOMPILE);

        SELECT x.SurveyId, s.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage, x.RespondentCount
        FROM #Answered AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.EventName END DESC,
                 x.EventId, x.SurveyId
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

        IF @Role <> 2
            INSERT INTO @Orgs (OrganizationId)
            SELECT DISTINCT m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
            WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
              AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT NULLIF(LTRIM(RTRIM(s.ImageName)), '') AS FileName
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL AND NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NOT NULL
          AND ((@Role = 2 AND @OrgId > 0 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId)
                                              OR (s.IsDefault = 1 AND (s.OrgId = @OrgId OR ISNULL(s.OrgId, 0) = 0))))
               OR (@Role <> 2
                   AND ((s.IsDefault = 1 AND (ISNULL(s.OrgId, 0) = 0 OR s.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)))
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
                WHERE s.IsDefault = 1 AND s.IsDeleted = 0 AND s.EMSEventId IS NULL AND (s.OrgId = @EventOrgId OR ISNULL(s.OrgId, 0) = 0)
                ORDER BY CASE WHEN s.OrgId = @EventOrgId THEN 0 ELSE 1 END, s.SurveyId;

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
          AND (@Pattern IS NULL OR s.SurveyTitle LIKE @Pattern OR e.EventName LIKE @Pattern)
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Role int = ISNULL(@RoleId, 0), @Found int, @IsDefault bit, @ScopeOrg int;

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
            WHERE @Role = 2 AND @OrgId > 0 AND s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
              AND (s.OrgId = @OrgId
                   OR (ISNULL(s.OrgId, 0) = 0
                       AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                                   INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
                                   WHERE q.SurveyId = s.SurveyId AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)))
        ) AS x
        ORDER BY x.IsDefault, x.SurveyTitle, x.SurveyId;
        RETURN;
    END

    IF @ActionId NOT IN (2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @Found = s.SurveyId, @IsDefault = ISNULL(s.IsDefault, 0)
    FROM Survey.SurveyDetails AS s
    WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
      AND @Role = 2 AND @OrgId > 0
      AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId) OR (s.IsDefault = 1 AND (s.OrgId = @OrgId OR ISNULL(s.OrgId, 0) = 0)));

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
        WHERE @ActionId = 4 OR @Pattern IS NULL OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(u.LastName, N', ', u.FirstName))) LIKE @Pattern OR e.EventName LIKE @Pattern
           OR (@QuestionId IS NOT NULL AND EXISTS (SELECT 1 FROM #Ans AS a2
                                                    WHERE a2.DonorId = d.DonorId AND a2.EventId = d.EventId AND a2.QuestionId = @QuestionId
                                                      AND ((NOT EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS ax WHERE ax.AnswerId = a2.AnswerId) AND a2.Answer LIKE @Pattern)
                                                           OR EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS ax INNER JOIN Donor.SurveyOption AS ao ON ao.OptionId = ax.OptionId
                                                                      WHERE ax.AnswerId = a2.AnswerId AND ao.OptionText LIKE @Pattern))));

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

CREATE OR ALTER PROCEDURE Donor.usp_Authentication_GetUser
    @Email    varchar(50)  = NULL,
    @Password nvarchar(50) = NULL,
    @UserId   int          = NULL,
    @OrgId    int          = NULL,
    @RoleId   int          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Id int, @PasswordMatches bit, @IsDeactivated bit, @ActiveRoleId int, @ActiveOrgId int, @AdminOrgCount int, @RequiresOrganization bit;
    DECLARE @Membership TABLE (OrgId int NOT NULL, RoleId int NOT NULL, IsHome bit NOT NULL, IsDMSAccess bit NOT NULL, IsActive bit NOT NULL, OrganizationName varchar(250) NOT NULL);
    DECLARE @Role TABLE (RoleId int NOT NULL PRIMARY KEY);
    DECLARE @RoleName TABLE (RoleId int NOT NULL PRIMARY KEY, RoleName varchar(20) NOT NULL);

    INSERT INTO @RoleName (RoleId, RoleName) VALUES (1, 'Super Admin'), (2, 'Admin'), (3, 'Donor');
    SET @ActiveOrgId = 0;
    SET @RequiresOrganization = 0;

    IF @UserId IS NOT NULL
        SELECT @Id = u.UserId, @PasswordMatches = CAST(0 AS bit)
        FROM dbo.UserDetails AS u
        WHERE u.UserId = @UserId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);
    ELSE
        SELECT TOP (1) @Id = u.UserId, @PasswordMatches = dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword)
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
        ORDER BY dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) DESC, u.UserId;

    INSERT INTO @Membership (OrgId, RoleId, IsHome, IsDMSAccess, IsActive, OrganizationName)
    SELECT m.OrgId, m.RoleId, m.IsHome, m.IsDMSAccess, m.IsActive, m.OrganizationName
    FROM Donor.fn_UserMembership(@Id, @Today) AS m;

    -- 070: the SuperAdmin role is retired; a role-1 membership grants nothing (not even the Donor role of its organisation)
    DELETE FROM @Membership WHERE RoleId = 1;

    SET @IsDeactivated = CASE WHEN EXISTS (SELECT 1 FROM @Membership WHERE IsDMSAccess = 1) THEN 0 ELSE 1 END;

    IF @Id IS NOT NULL AND @IsDeactivated = 0
        INSERT INTO @Role (RoleId)
        SELECT 2 WHERE EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1)
        UNION ALL
        SELECT 3 WHERE EXISTS (SELECT 1 FROM @Membership WHERE IsActive = 1);

    SET @ActiveRoleId = CASE WHEN EXISTS (SELECT 1 FROM @Role WHERE RoleId = @RoleId) THEN @RoleId ELSE (SELECT MIN(RoleId) FROM @Role) END;

    IF @ActiveRoleId = 2
    BEGIN
        SELECT @AdminOrgCount = COUNT(DISTINCT OrgId) FROM @Membership WHERE RoleId = 2 AND IsActive = 1;

        IF EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1 AND OrgId = @OrgId)
            SET @ActiveOrgId = @OrgId;
        ELSE IF @AdminOrgCount = 1
            SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE RoleId = 2 AND IsActive = 1;
        ELSE
            SET @RequiresOrganization = 1;
    END
    ELSE IF @ActiveRoleId = 3
    BEGIN
        SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE IsHome = 1 AND IsActive = 1;

        IF @ActiveOrgId IS NULL
            SELECT @ActiveOrgId = MIN(OrgId) FROM @Membership WHERE IsActive = 1;
    END;

    IF @UserId IS NULL AND @PasswordMatches = 1 AND @ActiveRoleId IS NOT NULL
        UPDATE dbo.UserDetails
        SET LastLoginDate = GETDATE(), JoinedDate = ISNULL(JoinedDate, GETDATE())
        WHERE UserId = @Id;

    SELECT u.UserId, u.Email, u.FirstName, ISNULL(u.LastName, '') AS LastName,
           ISNULL(@ActiveRoleId, 0) AS RoleId, ISNULL(n.RoleName, '') AS RoleName,
           ISNULL(@ActiveOrgId, 0) AS OrganizationId,
           ISNULL((SELECT TOP (1) m.OrganizationName FROM @Membership AS m WHERE m.OrgId = @ActiveOrgId), '') AS OrganizationName,
           @PasswordMatches AS PasswordMatches, @IsDeactivated AS IsDeactivated,
           CAST(CASE WHEN @ActiveRoleId IS NULL THEN 0 ELSE 1 END AS bit) AS CanSignIn, @RequiresOrganization AS RequiresOrganization
    FROM dbo.UserDetails AS u
    LEFT JOIN @RoleName AS n ON n.RoleId = @ActiveRoleId
    WHERE u.UserId = @Id;

    SELECT r.RoleId, n.RoleName
    FROM @Role AS r
    INNER JOIN @RoleName AS n ON n.RoleId = r.RoleId
    ORDER BY r.RoleId;

    SELECT m.OrgId AS OrganizationId, m.OrganizationName
    FROM @Membership AS m
    WHERE @RequiresOrganization = 1 AND m.RoleId = 2 AND m.IsActive = 1
    GROUP BY m.OrgId, m.OrganizationName
    ORDER BY m.OrganizationName, m.OrgId;

    SELECT ml.Menu_Id AS FeatureId, NULLIF(ml.M_P_Id, 0) AS ParentId, ml.Menu_Name AS Title,
           CAST(CASE WHEN ISNULL(ml.M_P_Id, 0) = 0 THEN 1 ELSE 2 END AS tinyint) AS Kind, NULLIF(ml.Routing, '') AS RoutePath, ml.Icons AS Icon,
           ml.Menu_Id AS SortOrder, CAST(1 AS tinyint) AS AccessRight
    FROM Donor.Menu_List AS ml
    WHERE @ActiveRoleId IS NOT NULL AND @RequiresOrganization = 0
      AND ml.RoleId = @ActiveRoleId AND ml.IsDeleted = 0 AND ml.Live_Flag = 1
    ORDER BY ml.Menu_Id;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Authentication_GetAccess
    @UserId int,
    @OrgId  int,
    @RoleId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Membership TABLE (OrgId int NOT NULL, RoleId int NOT NULL, IsDMSAccess bit NOT NULL, IsActive bit NOT NULL);

    INSERT INTO @Membership (OrgId, RoleId, IsDMSAccess, IsActive)
    SELECT m.OrgId, m.RoleId, m.IsDMSAccess, m.IsActive
    FROM Donor.fn_UserMembership(@UserId, @Today) AS m;

    -- 070: the SuperAdmin role is retired; a role-1 membership grants nothing
    DELETE FROM @Membership WHERE RoleId = 1;

    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM @Membership WHERE IsDMSAccess = 1)
                      AND ((@RoleId = 2 AND EXISTS (SELECT 1 FROM @Membership WHERE RoleId = 2 AND IsActive = 1 AND OrgId = @OrgId))
                           OR (@RoleId = 3 AND EXISTS (SELECT 1 FROM @Membership WHERE IsActive = 1 AND OrgId = @OrgId)))
                     THEN 1 ELSE 0 END AS bit) AS HasAccess;
END
GO

UPDATE Donor.Menu_List SET IsDeleted = 1 WHERE RoleId = 1 AND IsDeleted = 0;
GO

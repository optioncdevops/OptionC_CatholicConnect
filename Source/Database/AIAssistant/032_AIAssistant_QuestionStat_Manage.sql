-- AIAssistant.usp_QuestionStat_Manage: the question statistics (what users ask, how often, answered by the model or by the FAQ) and the "top questions" screen of the Acutis portal.
-- Safe to run more than once. Depends on 016 (KnowledgeVersion, KnowledgePage), 029 (QuestionStat, FaqEntry, FaqPhrase).
-- SAMPLE WINDOW: a sample lives 90 days (ChatTextRetentionDays) from the moment it was WRITTEN (SampleSetAt), because it is no longer rewritten (first writer wins): the retention job then clears it and the
-- next first message may write a new one. (Before the review of stage 5b a later model answer refreshed the sample and the window slid to 90 days after the LAST write; that is gone on purpose.)
-- PRIVACY: the row holds no user, no account and no organization name, so it is the same for every organization. The service passes sample texts only when they passed the safety screens and hold no
-- personal data or organization name; the retention job (script 033) clears the three sample columns after ChatTextRetentionDays, the counts stay. A row is never deleted: staff dismiss it.
-- The key is passed as 64 hex characters (@QuestionKeyHex, the SHA-256 of the normalized question, made by the service) and converted with CONVERT(binary(32), ..., 2).
--
-- @ActionId, in ascending order with no gaps:
--   1 = record one asked question (DefaultNumber.One), called by the chat; never blocks it (the service swallows an error): one row per (PortalCode, RoutePath, Language, QuestionKey), AskCount + 1 and
--       ModelAnswerCount + 1 (@AnswerSource 1, answered by the model) or FaqHitCount + 1 (@AnswerSource 2, answered from the FAQ), LastAskedAt. A page route that is not a page of the Published
--       catalog of the portal is stored as NULL (so a made-up route cannot multiply the rows). The sample (@SampleQuestion with its keywords @SampleTokenSet, and, from a model answer, @SampleAnswer) is written
--       ONLY WHEN THE ROW HOLDS NONE YET: the FIRST WRITER WINS and a later answer never overwrites it (a conversation or a user cannot steer the sample that staff will read, and a sample is never replaced
--       by a newer, possibly steered, one). A NULL sample leaves the sample as it is. The service calls this action only for the FIRST message of a conversation and not at all when the question or the
--       reply holds a user or organization name or looks personal, so neither the counts nor the sample can be inflated or steered by a conversation history. Returns one row: Id (-1 = the key is not valid).
--   2 = dismiss or restore a row (Two): @IsDismissed 1 hides it from the top list, 0 shows it again; RowsAffected 1, 0 = no change, -1 = no such row. Never a delete.
--   3 = RESERVED (Three; a statistic row is dismissed, never deleted: the action ends in THROW).
--   4 = get one row (Four) with the sample question and the sample answer (no row when it does not exist).
--   5 = list (Five): one page, then the total count. Filters portal, page (exact route), language, @NotPromoted = 1 (only rows with no FAQ entry made from them), @IncludeDismissed = 1; search =
--       prefix of the sample question; sort AskCount (the default, highest first), LastAskedAt, FaqHitCount or ModelAnswerCount. No sample answer text in the list (HasSampleAnswer instead).
--   6 = promote a row to a Draft FAQ entry (Six): the entry takes the portal, page, language, key, sample question (and its keywords as the canonical phrase) and the sample answer (empty when none
--       was kept), is stamped with the current Published version of the portal and CreatedBy = @UserId, and the row's PromotedFaqId is set. Returns one row: Id = the new entry, or -1 = no such
--       row, -2 = already promoted, -3 = no sample question is held (the retention job cleared it, or it was never kept), -4 = a FAQ entry for this question already exists in the same portal,
--       page and language, -5 = the question is already a phrase of another entry of the same scope.
-- Promote (ActionId 6) is screened by the SERVICE before it is called (the sample question and answer are read with ActionId 4 and screened for personal data, the safety rules and the names of every
-- organization); this procedure only stores. The Draft it makes is chat-derived text: the retention job (script 037, ActionId 5) clears the answer and phrases of an unedited promoted Draft after
-- ChatTextRetentionDays. The list sorts by AskCount through IX_QuestionStat_Top and by LastAskedAt through IX_QuestionStat_LastAsked; the sorts by FaqHitCount and ModelAnswerCount have no index and read
-- the table (an accepted decision, see the measured figures below and the header of script 029). The search is a prefix of the sample question (IX_QuestionStat_SampleQuestion, script 038).
-- Indexes used: UX_QuestionStat_Scope_Key (record, seek), IX_QuestionStat_Top (the list in its default order), UX_FaqEntry_Scope_Question, UX_FaqPhrase_Faq_Key, IX_FaqPhrase_PhraseKey,
--               UX_KnowledgeVersion_OnePublished, UX_KnowledgePage_Version_Route (the route check).
-- MEASURED on the scratch database aiassistant_scratch on 2026-12-08 with Source/Tests/Database/AIAssistant/phase-2-token-savings/db-plan-faq.sql (STATISTICS IO and TIME, rolled back) at 100,000 question rows,
-- logical reads of all tables of the call (the page and the total count) and elapsed ms of the first run:
--   ActionId 5 first page of 20, default order (IX_QuestionStat_Top): 1,596 reads, 76 ms cold (20 ms warm in db-test-faq.ps1); filtered by portal and language: 1,597 reads, 26 ms; a deep page 500: 1,700 reads, 35 ms;
--     sorted by LastAskedAt (IX_QuestionStat_LastAsked): 1,596 reads, 20 ms.
--   ActionId 5 search by prefix of the sample question, a search that matches about 1,100 rows: 6,920 reads, 16 ms with IX_QuestionStat_SampleQuestion (script 038); 25,361 reads and 59 ms without it (a scan of the table,
--     measured with db-test-faq.ps1 before the index existed; 1,540 reads and 45 ms in the same harness with it).
--   ActionId 5 sorted by FaqHitCount or ModelAnswerCount (NO index, an accepted decision, header of script 029): 28,101 reads, about 100 ms.
--   ActionId 1 record one asked question (an update of one existing row, UX_QuestionStat_Scope_Key): 22 reads, 1 ms.
-- db-test-faq.ps1 asserts the limits (section 8) and prints its own figures on every run.
CREATE OR ALTER PROCEDURE AIAssistant.usp_QuestionStat_Manage
    @ActionId        int,
    @Id              bigint         = NULL,
    @PortalCode      varchar(30)    = NULL,
    @RoutePath       nvarchar(200)  = NULL,
    @Language        varchar(10)    = NULL,
    @QuestionKeyHex  char(64)       = NULL,
    @SampleQuestion  nvarchar(300)  = NULL,
    @SampleAnswer    nvarchar(4000) = NULL,
    @SampleTokenSet  nvarchar(400)  = NULL,
    @AnswerSource    tinyint        = NULL,
    @IsDismissed     bit            = NULL,
    @NotPromoted     bit            = NULL,
    @IncludeDismissed bit           = NULL,
    @UserId          int            = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- record one asked question
    BEGIN
        BEGIN TRY
            DECLARE @Key binary(32) = TRY_CONVERT(binary(32), @QuestionKeyHex, 2);
            DECLARE @StatId bigint;
            IF @Key IS NULL
                SET @StatId = -1;
            ELSE
            BEGIN
                IF @RoutePath IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id
                                                         WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND p.RoutePath = @RoutePath)
                    SET @RoutePath = NULL;

                BEGIN TRANSACTION;
                IF @RoutePath IS NULL
                    SELECT @StatId = Id FROM AIAssistant.QuestionStat WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode AND RoutePath IS NULL AND Language = @Language AND QuestionKey = @Key;
                ELSE
                    SELECT @StatId = Id FROM AIAssistant.QuestionStat WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode AND RoutePath = @RoutePath AND Language = @Language AND QuestionKey = @Key;

                IF @StatId IS NULL
                BEGIN
                    INSERT INTO AIAssistant.QuestionStat (PortalCode, RoutePath, Language, QuestionKey, SampleQuestion, SampleAnswer, SampleTokenSet, SampleSetAt, AskCount, ModelAnswerCount, FaqHitCount)
                    VALUES (@PortalCode, @RoutePath, @Language, @Key, @SampleQuestion, CASE WHEN @AnswerSource = 1 THEN @SampleAnswer END, @SampleTokenSet,
                            CASE WHEN @SampleQuestion IS NOT NULL THEN SYSUTCDATETIME() END,
                            1, CASE WHEN @AnswerSource = 1 THEN 1 ELSE 0 END, CASE WHEN @AnswerSource = 2 THEN 1 ELSE 0 END);
                    SET @StatId = CAST(SCOPE_IDENTITY() AS bigint);
                END
                ELSE
                    UPDATE AIAssistant.QuestionStat
                    SET AskCount = AskCount + 1,
                        ModelAnswerCount = ModelAnswerCount + CASE WHEN @AnswerSource = 1 THEN 1 ELSE 0 END,
                        FaqHitCount = FaqHitCount + CASE WHEN @AnswerSource = 2 THEN 1 ELSE 0 END,
                        LastAskedAt = SYSUTCDATETIME(),
                        -- FIRST WRITER WINS: a sample is written only when the row holds none, and the question and the answer are written together; a later answer never overwrites it, so a steered answer cannot replace a sample
                        SampleSetAt = CASE WHEN SampleQuestion IS NULL AND @SampleQuestion IS NOT NULL THEN SYSUTCDATETIME() ELSE SampleSetAt END,
                        SampleTokenSet = CASE WHEN SampleQuestion IS NULL AND @SampleQuestion IS NOT NULL THEN @SampleTokenSet ELSE SampleTokenSet END,
                        SampleAnswer = CASE WHEN SampleQuestion IS NULL AND @SampleQuestion IS NOT NULL AND @AnswerSource = 1 THEN @SampleAnswer ELSE SampleAnswer END,
                        SampleQuestion = CASE WHEN SampleQuestion IS NULL AND @SampleQuestion IS NOT NULL THEN @SampleQuestion ELSE SampleQuestion END
                    WHERE Id = @StatId;
                COMMIT TRANSACTION;
            END;
            SELECT @StatId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- dismiss or restore
    BEGIN
        DECLARE @Rows int = -1;
        IF EXISTS (SELECT 1 FROM AIAssistant.QuestionStat WHERE Id = @Id)
        BEGIN
            UPDATE AIAssistant.QuestionStat
            SET IsDismissed = @IsDismissed, DismissedBy = CASE WHEN @IsDismissed = 1 THEN @UserId END, DismissedAt = CASE WHEN @IsDismissed = 1 THEN SYSUTCDATETIME() END
            WHERE Id = @Id AND IsDismissed <> @IsDismissed;
            SET @Rows = @@ROWCOUNT;
        END;
        SELECT @Rows AS RowsAffected;
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A question statistic is dismissed, never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one row
        SELECT s.Id, s.PortalCode, s.RoutePath, s.Language, s.SampleQuestion, s.SampleAnswer, s.AskCount, s.ModelAnswerCount, s.FaqHitCount, s.FirstAskedAt, s.LastAskedAt, s.PromotedFaqId,
               s.IsDismissed, s.DismissedBy, s.DismissedAt
        FROM AIAssistant.QuestionStat AS s
        WHERE s.Id = @Id;
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        IF @SortBy IS NULL OR (@SortBy = N'AskCount' AND @SortDescending = 1)
            -- the default order (most asked first): the keys come from IX_QuestionStat_Top in its own order (no sort), then the columns of the page rows only are read from the table
            WITH Page AS
            (
                SELECT t.Id, t.AskCount
                FROM AIAssistant.QuestionStat AS t
                WHERE (@PortalCode IS NULL OR t.PortalCode = @PortalCode) AND (@RoutePath IS NULL OR t.RoutePath = @RoutePath) AND (@Language IS NULL OR t.Language = @Language)
                  AND (@NotPromoted IS NULL OR @NotPromoted = 0 OR t.PromotedFaqId IS NULL) AND (@IncludeDismissed = 1 OR t.IsDismissed = 0)
                  AND (@Search IS NULL OR t.SampleQuestion LIKE @Search + N'%')
                ORDER BY t.AskCount DESC, t.Id DESC
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            )
            SELECT s.Id, s.PortalCode, s.RoutePath, s.Language, s.SampleQuestion, CAST(CASE WHEN s.SampleAnswer IS NULL THEN 0 ELSE 1 END AS bit) AS HasSampleAnswer, s.AskCount, s.ModelAnswerCount,
                   s.FaqHitCount, s.FirstAskedAt, s.LastAskedAt, s.PromotedFaqId, s.IsDismissed
            FROM Page AS pg
            INNER JOIN AIAssistant.QuestionStat AS s ON s.Id = pg.Id
            ORDER BY pg.AskCount DESC, pg.Id DESC
            OPTION (RECOMPILE);
        ELSE
        BEGIN
        -- any other order: page the keys first, then read the columns of the page rows only
        ;WITH Page AS
        (
            SELECT t.Id, t.AskCount
            FROM AIAssistant.QuestionStat AS t
            WHERE (@PortalCode IS NULL OR t.PortalCode = @PortalCode) AND (@RoutePath IS NULL OR t.RoutePath = @RoutePath) AND (@Language IS NULL OR t.Language = @Language)
              AND (@NotPromoted IS NULL OR @NotPromoted = 0 OR t.PromotedFaqId IS NULL) AND (@IncludeDismissed = 1 OR t.IsDismissed = 0)
              AND (@Search IS NULL OR t.SampleQuestion LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'LastAskedAt' AND @SortDescending = 1 THEN t.LastAskedAt END DESC,
                     CASE WHEN @SortBy = N'LastAskedAt' AND @SortDescending = 0 THEN t.LastAskedAt END ASC,
                     CASE WHEN @SortBy = N'FaqHitCount' AND @SortDescending = 1 THEN t.FaqHitCount END DESC,
                     CASE WHEN @SortBy = N'FaqHitCount' AND @SortDescending = 0 THEN t.FaqHitCount END ASC,
                     CASE WHEN @SortBy = N'ModelAnswerCount' AND @SortDescending = 1 THEN t.ModelAnswerCount END DESC,
                     CASE WHEN @SortBy = N'ModelAnswerCount' AND @SortDescending = 0 THEN t.ModelAnswerCount END ASC,
                     CASE WHEN @SortBy = N'AskCount' AND @SortDescending = 0 THEN t.AskCount END ASC,
                     CASE WHEN ISNULL(@SortBy, N'AskCount') = N'AskCount' AND (@SortBy IS NULL OR @SortDescending = 1) THEN t.AskCount END DESC,
                     t.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT s.Id, s.PortalCode, s.RoutePath, s.Language, s.SampleQuestion, CAST(CASE WHEN s.SampleAnswer IS NULL THEN 0 ELSE 1 END AS bit) AS HasSampleAnswer, s.AskCount, s.ModelAnswerCount,
               s.FaqHitCount, s.FirstAskedAt, s.LastAskedAt, s.PromotedFaqId, s.IsDismissed
        FROM Page AS pg
        INNER JOIN AIAssistant.QuestionStat AS s ON s.Id = pg.Id
        ORDER BY CASE WHEN @SortBy = N'LastAskedAt' AND @SortDescending = 1 THEN s.LastAskedAt END DESC,
                 CASE WHEN @SortBy = N'LastAskedAt' AND @SortDescending = 0 THEN s.LastAskedAt END ASC,
                 CASE WHEN @SortBy = N'FaqHitCount' AND @SortDescending = 1 THEN s.FaqHitCount END DESC,
                 CASE WHEN @SortBy = N'FaqHitCount' AND @SortDescending = 0 THEN s.FaqHitCount END ASC,
                 CASE WHEN @SortBy = N'ModelAnswerCount' AND @SortDescending = 1 THEN s.ModelAnswerCount END DESC,
                 CASE WHEN @SortBy = N'ModelAnswerCount' AND @SortDescending = 0 THEN s.ModelAnswerCount END ASC,
                 CASE WHEN @SortBy = N'AskCount' AND @SortDescending = 0 THEN s.AskCount END ASC,
                 CASE WHEN ISNULL(@SortBy, N'AskCount') = N'AskCount' AND (@SortBy IS NULL OR @SortDescending = 1) THEN s.AskCount END DESC,
                 s.Id DESC
        OPTION (RECOMPILE);
        END;

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.QuestionStat AS t
        WHERE (@PortalCode IS NULL OR t.PortalCode = @PortalCode) AND (@RoutePath IS NULL OR t.RoutePath = @RoutePath) AND (@Language IS NULL OR t.Language = @Language)
          AND (@NotPromoted IS NULL OR @NotPromoted = 0 OR t.PromotedFaqId IS NULL) AND (@IncludeDismissed = 1 OR t.IsDismissed = 0)
          AND (@Search IS NULL OR t.SampleQuestion LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- promote a row to a Draft FAQ entry
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @FaqId int, @StatPortal varchar(30), @StatRoute nvarchar(200), @StatLanguage varchar(10), @StatKey binary(32), @StatQuestion nvarchar(300), @StatAnswer nvarchar(4000),
                    @StatTokenSet nvarchar(400), @StatPromoted int, @StatFound bit = 0;
            SELECT @StatFound = 1, @StatPortal = PortalCode, @StatRoute = RoutePath, @StatLanguage = Language, @StatKey = QuestionKey, @StatQuestion = SampleQuestion, @StatAnswer = SampleAnswer,
                   @StatTokenSet = SampleTokenSet, @StatPromoted = PromotedFaqId
            FROM AIAssistant.QuestionStat WITH (UPDLOCK) WHERE Id = @Id;

            IF @StatFound = 0
                SET @FaqId = -1;
            ELSE IF @StatPromoted IS NOT NULL
                SET @FaqId = -2;
            ELSE IF @StatQuestion IS NULL
                SET @FaqId = -3;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.FaqEntry WITH (UPDLOCK, HOLDLOCK)
                            WHERE PortalCode = @StatPortal AND Language = @StatLanguage AND QuestionKey = @StatKey AND (RoutePath = @StatRoute OR (RoutePath IS NULL AND @StatRoute IS NULL)))
                SET @FaqId = -4;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS p WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId
                            WHERE p.PhraseKey = @StatKey AND e.PortalCode = @StatPortal AND e.Language = @StatLanguage AND e.Status <> 4 AND (e.RoutePath = @StatRoute OR (e.RoutePath IS NULL AND @StatRoute IS NULL)))
                SET @FaqId = -5;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, KnowledgeVersionNumber, CreatedBy)
                VALUES (@StatPortal, @StatRoute, @StatLanguage, @StatQuestion, @StatKey, ISNULL(@StatAnswer, N''), 1,
                        (SELECT v.VersionNumber FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = @StatPortal AND v.Status = 2), @UserId);
                SET @FaqId = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet) VALUES (@FaqId, @StatQuestion, @StatKey, ISNULL(@StatTokenSet, N''));
                UPDATE AIAssistant.QuestionStat SET PromotedFaqId = @FaqId WHERE Id = @Id;
            END;
            COMMIT TRANSACTION;
            SELECT @FaqId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

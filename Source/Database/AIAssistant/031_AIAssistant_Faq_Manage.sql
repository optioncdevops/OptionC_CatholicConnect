-- AIAssistant.usp_Faq_Manage (the FAQ page of the Acutis portal, the staff side, and the usage record of an answer from the FAQ) and AIAssistant.usp_Faq_Lookup (the chat hot path).
-- Safe to run more than once. Depends on 016 (KnowledgeVersion) and 029 (FaqEntry, FaqPhrase, AssistantRequest.Source).
-- The text, the keys and the token sets are made by the service (it normalizes with one rule set in code); the procedures never normalize text. A key is passed as 64 hex characters
-- (@QuestionKeyHex, the SHA-256 of the normalized text) and converted here with CONVERT(binary(32), ..., 2). An entry is NEVER deleted: it is retired (Status 4).
-- The knowledge-version link is computed, never written: NeedsReview = 1 when the entry is Active and the portal has a Published knowledge version newer than the one the answer was written
-- (or last saved) against (a NULL version counts as older than any version). An entry flagged this way STILL answers in the chat: a FAQ answer is staff-approved text, so it keeps
-- answering until staff review it; the flag only shows staff what to review. Saving an entry (ActionId 2) stamps it with the current Published version, which clears the flag.
--
-- AIAssistant.usp_Faq_Manage, @ActionId, in ascending order with no gaps:
--   1 = add an entry as a Draft (DefaultNumber.One): the question, the answer and the set of phrases (@PhrasesJson, a JSON array of {PhraseText, PhraseKey, TokenSet}; it must hold the
--       canonical question's key); one transaction. Id -1 = unknown portal, -2 = this question already exists in the same portal, page and language, -3 = a phrase is already used by
--       another entry (not retired) of the same portal, page and language, -4 = the phrase set is empty, is not valid JSON or lacks the canonical question. Returns one row: Id.
--   2 = update an entry (Two): replaces the page, language, question, answer, estimate and the whole phrase set, stamps UpdatedBy/UpdatedAt and the current Published version number. The portal
--       never changes. RowsAffected 1, -1 = no such entry, -2 duplicate question, -3 phrase in use by another entry, -4 invalid phrase set.
--   3 = RESERVED (Three; an entry is retired, never deleted: the action ends in THROW).
--   4 = get one entry (Four): result set 1 the entry with NeedsReview and the current Published version (no row when it does not exist), result set 2 its phrases (IsCanonical = 1 for the question).
--   5 = list entries (Five): one page, then the total count. Filters portal, page (exact route), language, status, needs-review flag; search = prefix of the question; sort QuestionText, HitCount,
--       LastHitAt, Status or CreatedAt (default newest first). No answer text in the list.
--   6 = set the status (Six): 1 Draft, 2 Active, 3 Needs Review, 4 Retired. RowsAffected 1, 0 = already in that status, -1 = no such entry, -2 = cannot activate an entry with no answer,
--       -3 = leaving Retired would make a phrase used by two entries of the same scope.
--   7 = record one answer from the FAQ (Seven), called by the chat: bumps HitCount, LastHitAt and SavedTokensTotal of the entry and writes the usage row (AssistantRequest with Source 2,
--       no key, provider or model, not billable, four token counts 0, Cost 0 so it is not counted as unpriced, SavedTokens = the estimate) in one transaction. Returns one row: RequestId
--       (-1 when the entry does not exist, nothing written). Here @UserId is the portal user of the chat.
-- Indexes used: UX_FaqEntry_Scope_Question, IX_FaqEntry_PortalStatus, UX_FaqPhrase_Faq_Key, IX_FaqPhrase_PhraseKey, UX_KnowledgeVersion_OnePublished.
--
-- AIAssistant.usp_Faq_Lookup, @ActionId, in ascending order with no gaps (read only; the chat calls it before any model call):
--   1 = the exact match (One): the Active entry that has a phrase with @PhraseKeyHex in the portal, language and page (the entry of the page wins over the entry of every page; then the more
--       used entry, then the lower id). Zero or one row: Id, RoutePath, Language, AnswerText, EstimatedTokensSaved. One index seek on IX_FaqPhrase_PhraseKey.
--   2 = the candidates for the keyword-overlap match (Two): the Active phrases of the portal, language and page and of every page, at most @MaxCandidates, page entries first, then the more used
--       entries. Rows: FaqId, RoutePath, TokenSet. The service computes the overlap in code over this small set.
--   3 = the Active entry by id (Three) for the portal and language: the same columns as ActionId 1 (the service reads the answer of the best candidate).
-- Indexes used: IX_FaqPhrase_PhraseKey, IX_FaqEntry_Active (filtered, Status = 2), UX_FaqPhrase_Faq_Key, PK_FaqEntry.
-- MEASURED on the scratch database aiassistant_scratch on 2026-12-08 with Source/Tests/Database/AIAssistant/phase-2-token-savings/db-plan-faq.sql (STATISTICS IO and TIME, rolled back) at 100,000 question rows,
-- 2,500 Active entries and 5,000 phrases, logical reads of all tables of the call and elapsed ms of the first run:
--   usp_Faq_Lookup 1 exact match, a hit: 4 reads, 21 ms (one seek on IX_FaqPhrase_PhraseKey, one on PK_FaqEntry); a miss: 2 reads, 0 ms.
--   usp_Faq_Lookup 2 the 200 candidates of a page: 113 reads, 9 ms (IX_FaqEntry_Active).
--   usp_Faq_Manage 5 the FAQ list, first page of 20 and the total count: 158 reads, 81 ms (cold, 14 ms warm in db-test-faq.ps1); a search by prefix: 188 reads, 22 ms (245 reads before IX_FaqEntry_QuestionText of script 038: a small gain on a small table, kept because the index is narrow and the table is rarely written).
-- db-test-faq.ps1 asserts the limits (section 8) and prints its own figures on every run.
CREATE OR ALTER PROCEDURE AIAssistant.usp_Faq_Manage
    @ActionId             int,
    @Id                   int            = NULL,
    @PortalCode           varchar(30)    = NULL,
    @RoutePath            nvarchar(200)  = NULL,
    @Language             varchar(10)    = NULL,
    @QuestionText         nvarchar(300)  = NULL,
    @QuestionKeyHex       char(64)       = NULL,
    @AnswerText           nvarchar(4000) = NULL,
    @EstimatedTokensSaved int            = NULL,
    @PhrasesJson          nvarchar(max)  = NULL,
    @Status               tinyint        = NULL,
    @NeedsReview          bit            = NULL,
    @AccountId            int            = NULL,
    @ConversationId       bigint         = NULL,
    @LatencyMs            int            = NULL,
    @SavedTokens          bigint         = NULL,
    @UserId               int            = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 10,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Key binary(32) = TRY_CONVERT(binary(32), @QuestionKeyHex, 2);
    DECLARE @Phrases TABLE (PhraseText nvarchar(300) NOT NULL, PhraseKey binary(32) NOT NULL PRIMARY KEY, TokenSet nvarchar(400) NOT NULL);
    IF @ActionId IN (1, 2) AND ISJSON(@PhrasesJson) = 1
        INSERT INTO @Phrases (PhraseText, PhraseKey, TokenSet)
        SELECT x.PhraseText, x.PhraseKey, x.TokenSet
        FROM (SELECT j.PhraseText, TRY_CONVERT(binary(32), j.PhraseKey, 2) AS PhraseKey, ISNULL(j.TokenSet, N'') AS TokenSet,
                     ROW_NUMBER() OVER (PARTITION BY j.PhraseKey ORDER BY (SELECT NULL)) AS RowNumber
              FROM OPENJSON(@PhrasesJson) WITH (PhraseText nvarchar(300) '$.PhraseText', PhraseKey char(64) '$.PhraseKey', TokenSet nvarchar(400) '$.TokenSet') AS j
              WHERE j.PhraseText IS NOT NULL AND LEN(j.PhraseKey) = 64) AS x
        WHERE x.RowNumber = 1 AND x.PhraseKey IS NOT NULL;

    IF @ActionId = 1        -- add an entry as a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int;
            IF @Key IS NULL OR NOT EXISTS (SELECT 1 FROM @Phrases WHERE PhraseKey = @Key)
                SET @NewId = -4;
            ELSE IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgePortal WHERE Code = @PortalCode)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.FaqEntry WITH (UPDLOCK, HOLDLOCK)
                            WHERE PortalCode = @PortalCode AND Language = @Language AND QuestionKey = @Key AND (RoutePath = @RoutePath OR (RoutePath IS NULL AND @RoutePath IS NULL)))
                SET @NewId = -2;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS p WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN @Phrases AS n ON n.PhraseKey = p.PhraseKey
                            INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId
                            WHERE e.PortalCode = @PortalCode AND e.Language = @Language AND e.Status <> 4 AND (e.RoutePath = @RoutePath OR (e.RoutePath IS NULL AND @RoutePath IS NULL)))
                SET @NewId = -3;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.FaqEntry (PortalCode, RoutePath, Language, QuestionText, QuestionKey, AnswerText, Status, KnowledgeVersionNumber, EstimatedTokensSaved, CreatedBy)
                VALUES (@PortalCode, @RoutePath, @Language, @QuestionText, @Key, @AnswerText, 1,
                        (SELECT v.VersionNumber FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = @PortalCode AND v.Status = 2), @EstimatedTokensSaved, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet) SELECT @NewId, PhraseText, PhraseKey, TokenSet FROM @Phrases;
            END;
            COMMIT TRANSACTION;
            SELECT @NewId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update an entry and replace its phrases
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Rows int, @EntryPortal varchar(30);
            SELECT @EntryPortal = PortalCode FROM AIAssistant.FaqEntry WITH (UPDLOCK) WHERE Id = @Id;
            IF @EntryPortal IS NULL
                SET @Rows = -1;
            ELSE IF @Key IS NULL OR NOT EXISTS (SELECT 1 FROM @Phrases WHERE PhraseKey = @Key)
                SET @Rows = -4;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.FaqEntry WITH (UPDLOCK, HOLDLOCK)
                            WHERE PortalCode = @EntryPortal AND Language = @Language AND QuestionKey = @Key AND Id <> @Id AND (RoutePath = @RoutePath OR (RoutePath IS NULL AND @RoutePath IS NULL)))
                SET @Rows = -2;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS p WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN @Phrases AS n ON n.PhraseKey = p.PhraseKey
                            INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId
                            WHERE e.Id <> @Id AND e.PortalCode = @EntryPortal AND e.Language = @Language AND e.Status <> 4 AND (e.RoutePath = @RoutePath OR (e.RoutePath IS NULL AND @RoutePath IS NULL)))
                SET @Rows = -3;
            ELSE
            BEGIN
                UPDATE AIAssistant.FaqEntry
                SET RoutePath = @RoutePath, Language = @Language, QuestionText = @QuestionText, QuestionKey = @Key, AnswerText = @AnswerText, EstimatedTokensSaved = @EstimatedTokensSaved,
                    KnowledgeVersionNumber = (SELECT v.VersionNumber FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = @EntryPortal AND v.Status = 2),
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;
                DELETE FROM AIAssistant.FaqPhrase WHERE FaqId = @Id;
                INSERT INTO AIAssistant.FaqPhrase (FaqId, PhraseText, PhraseKey, TokenSet) SELECT @Id, PhraseText, PhraseKey, TokenSet FROM @Phrases;
                SET @Rows = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @Rows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A FAQ entry is retired, never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one entry and its phrases
    BEGIN
        SELECT e.Id, e.PortalCode, e.RoutePath, e.Language, e.QuestionText, e.AnswerText, e.Status, e.HitCount, e.LastHitAt, e.KnowledgeVersionNumber,
               v.VersionNumber AS CurrentKnowledgeVersionNumber,
               CAST(CASE WHEN e.Status = 2 AND v.VersionNumber IS NOT NULL AND ISNULL(e.KnowledgeVersionNumber, 0) < v.VersionNumber THEN 1 ELSE 0 END AS bit) AS NeedsReview,
               e.EstimatedTokensSaved, e.SavedTokensTotal, e.CreatedBy, e.CreatedAt, e.UpdatedBy, e.UpdatedAt
        FROM AIAssistant.FaqEntry AS e
        LEFT JOIN AIAssistant.KnowledgeVersion AS v ON v.PortalCode = e.PortalCode AND v.Status = 2
        WHERE e.Id = @Id;

        SELECT p.Id, p.PhraseText, CAST(CASE WHEN p.PhraseKey = e.QuestionKey THEN 1 ELSE 0 END AS bit) AS IsCanonical
        FROM AIAssistant.FaqPhrase AS p
        INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId
        WHERE p.FaqId = @Id
        ORDER BY CASE WHEN p.PhraseKey = e.QuestionKey THEN 0 ELSE 1 END, p.Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        -- the Published version number of each portal, read once (at most one row per portal): joining the table for every entry would cost two reads per entry
        DECLARE @Published TABLE (PortalCode varchar(30) NOT NULL PRIMARY KEY, VersionNumber int NOT NULL);
        INSERT INTO @Published (PortalCode, VersionNumber) SELECT v.PortalCode, v.VersionNumber FROM AIAssistant.KnowledgeVersion AS v WHERE v.Status = 2;

        -- page the keys first, then read the columns and the phrase count of the page rows only (the phrase count must not be computed for every row before the page is cut)
        ;WITH Page AS
        (
            SELECT e.Id, e.QuestionText, e.HitCount, e.LastHitAt, e.Status, e.CreatedAt
            FROM AIAssistant.FaqEntry AS e
            LEFT JOIN @Published AS v ON v.PortalCode = e.PortalCode
            WHERE (@PortalCode IS NULL OR e.PortalCode = @PortalCode) AND (@RoutePath IS NULL OR e.RoutePath = @RoutePath) AND (@Language IS NULL OR e.Language = @Language)
              AND (@Status IS NULL OR e.Status = @Status) AND (@Search IS NULL OR e.QuestionText LIKE @Search + N'%')
              AND (@NeedsReview IS NULL OR @NeedsReview = CASE WHEN e.Status = 2 AND v.VersionNumber IS NOT NULL AND ISNULL(e.KnowledgeVersionNumber, 0) < v.VersionNumber THEN 1 ELSE 0 END)
            ORDER BY CASE WHEN @SortBy = N'QuestionText' AND @SortDescending = 1 THEN e.QuestionText END DESC,
                     CASE WHEN @SortBy = N'QuestionText' AND @SortDescending = 0 THEN e.QuestionText END ASC,
                     CASE WHEN @SortBy = N'HitCount' AND @SortDescending = 1 THEN e.HitCount END DESC,
                     CASE WHEN @SortBy = N'HitCount' AND @SortDescending = 0 THEN e.HitCount END ASC,
                     CASE WHEN @SortBy = N'LastHitAt' AND @SortDescending = 1 THEN e.LastHitAt END DESC,
                     CASE WHEN @SortBy = N'LastHitAt' AND @SortDescending = 0 THEN e.LastHitAt END ASC,
                     CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN e.Status END DESC,
                     CASE WHEN @SortBy = N'Status' AND @SortDescending = 0 THEN e.Status END ASC,
                     CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 1 THEN e.CreatedAt END DESC,
                     CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN e.CreatedAt END ASC,
                     e.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT e.Id, e.PortalCode, e.RoutePath, e.Language, e.QuestionText, e.Status, e.HitCount, e.LastHitAt, e.KnowledgeVersionNumber,
               v.VersionNumber AS CurrentKnowledgeVersionNumber,
               CAST(CASE WHEN e.Status = 2 AND v.VersionNumber IS NOT NULL AND ISNULL(e.KnowledgeVersionNumber, 0) < v.VersionNumber THEN 1 ELSE 0 END AS bit) AS NeedsReview,
               e.EstimatedTokensSaved, e.SavedTokensTotal, (SELECT COUNT(1) FROM AIAssistant.FaqPhrase AS p WHERE p.FaqId = e.Id) AS PhraseCount, e.UpdatedAt
        FROM Page AS pg
        INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = pg.Id
        LEFT JOIN @Published AS v ON v.PortalCode = e.PortalCode
        ORDER BY CASE WHEN @SortBy = N'QuestionText' AND @SortDescending = 1 THEN pg.QuestionText END DESC,
                 CASE WHEN @SortBy = N'QuestionText' AND @SortDescending = 0 THEN pg.QuestionText END ASC,
                 CASE WHEN @SortBy = N'HitCount' AND @SortDescending = 1 THEN pg.HitCount END DESC,
                 CASE WHEN @SortBy = N'HitCount' AND @SortDescending = 0 THEN pg.HitCount END ASC,
                 CASE WHEN @SortBy = N'LastHitAt' AND @SortDescending = 1 THEN pg.LastHitAt END DESC,
                 CASE WHEN @SortBy = N'LastHitAt' AND @SortDescending = 0 THEN pg.LastHitAt END ASC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN pg.Status END DESC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 0 THEN pg.Status END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 1 THEN pg.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN pg.CreatedAt END ASC,
                 pg.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.FaqEntry AS e
        LEFT JOIN @Published AS v ON v.PortalCode = e.PortalCode
        WHERE (@PortalCode IS NULL OR e.PortalCode = @PortalCode) AND (@RoutePath IS NULL OR e.RoutePath = @RoutePath) AND (@Language IS NULL OR e.Language = @Language)
          AND (@Status IS NULL OR e.Status = @Status) AND (@Search IS NULL OR e.QuestionText LIKE @Search + N'%')
          AND (@NeedsReview IS NULL OR @NeedsReview = CASE WHEN e.Status = 2 AND v.VersionNumber IS NOT NULL AND ISNULL(e.KnowledgeVersionNumber, 0) < v.VersionNumber THEN 1 ELSE 0 END)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set the status
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Current tinyint, @CurrentPortal varchar(30), @CurrentRoute nvarchar(200), @CurrentLanguage varchar(10), @CurrentAnswer nvarchar(4000), @StatusRows int;
            SELECT @Current = Status, @CurrentPortal = PortalCode, @CurrentRoute = RoutePath, @CurrentLanguage = Language, @CurrentAnswer = AnswerText
            FROM AIAssistant.FaqEntry WITH (UPDLOCK) WHERE Id = @Id;
            IF @Current IS NULL
                SET @StatusRows = -1;
            ELSE IF @Current = @Status
                SET @StatusRows = 0;
            ELSE IF @Status = 2 AND LEN(ISNULL(@CurrentAnswer, N'')) = 0
                SET @StatusRows = -2;
            ELSE IF @Current = 4 AND EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS mine
                                             INNER JOIN AIAssistant.FaqPhrase AS other ON other.PhraseKey = mine.PhraseKey AND other.FaqId <> mine.FaqId
                                             INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = other.FaqId
                                             WHERE mine.FaqId = @Id AND e.PortalCode = @CurrentPortal AND e.Language = @CurrentLanguage AND e.Status <> 4
                                               AND (e.RoutePath = @CurrentRoute OR (e.RoutePath IS NULL AND @CurrentRoute IS NULL)))
                SET @StatusRows = -3;
            ELSE
            BEGIN
                UPDATE AIAssistant.FaqEntry SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
                SET @StatusRows = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @StatusRows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- record one answer from the FAQ (hit counters and the usage row)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Saved bigint = ISNULL(@SavedTokens, 0), @RequestId bigint;
            UPDATE AIAssistant.FaqEntry SET HitCount = HitCount + 1, LastHitAt = SYSUTCDATETIME(), SavedTokensTotal = SavedTokensTotal + @Saved WHERE Id = @Id;
            IF @@ROWCOUNT = 0
                SET @RequestId = -1;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.AssistantRequest (ConversationId, AccountId, UserId, CredentialId, KeySource, IsBillable, ProviderId, ModelId, InputTokens, OutputTokens, CacheReadTokens,
                                                          CacheWriteTokens, WeightedTokens, Cost, LatencyMs, Outcome, ErrorCode, IsEstimated, Source, SavedTokens)
                VALUES (@ConversationId, @AccountId, @UserId, NULL, NULL, 0, NULL, NULL, 0, 0, 0, 0, 0, 0, @LatencyMs, 1, NULL, 0, 2, @Saved);
                SET @RequestId = CAST(SCOPE_IDENTITY() AS bigint);
            END;
            COMMIT TRANSACTION;
            SELECT @RequestId AS RequestId;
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

CREATE OR ALTER PROCEDURE AIAssistant.usp_Faq_Lookup
    @ActionId      int,
    @PortalCode    varchar(30)   = NULL,
    @RoutePath     nvarchar(200) = NULL,
    @Language      varchar(10)   = NULL,
    @PhraseKeyHex  char(64)      = NULL,
    @MaxCandidates int           = 200,
    @Id            int           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1        -- the exact match: one index seek on the phrase key
    BEGIN
        DECLARE @PhraseKey binary(32) = TRY_CONVERT(binary(32), @PhraseKeyHex, 2);
        SELECT TOP (1) e.Id, e.RoutePath, e.Language, e.AnswerText, e.EstimatedTokensSaved
        FROM AIAssistant.FaqPhrase AS p
        INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId
        WHERE p.PhraseKey = @PhraseKey AND e.Status = 2 AND e.PortalCode = @PortalCode AND e.Language = @Language AND (e.RoutePath = @RoutePath OR e.RoutePath IS NULL)
        ORDER BY CASE WHEN e.RoutePath IS NULL THEN 1 ELSE 0 END, e.HitCount DESC, e.Id;
    END
    ELSE IF @ActionId = 2   -- the candidates for the keyword-overlap match
    BEGIN
        SELECT TOP (@MaxCandidates) p.FaqId, e.RoutePath, p.TokenSet
        FROM AIAssistant.FaqEntry AS e
        INNER JOIN AIAssistant.FaqPhrase AS p ON p.FaqId = e.Id
        WHERE e.Status = 2 AND e.PortalCode = @PortalCode AND e.Language = @Language AND (e.RoutePath = @RoutePath OR e.RoutePath IS NULL) AND p.TokenSet <> N''
        ORDER BY CASE WHEN e.RoutePath IS NULL THEN 1 ELSE 0 END, e.HitCount DESC, e.Id, p.Id;
    END
    ELSE IF @ActionId = 3   -- the Active entry by id
        SELECT e.Id, e.RoutePath, e.Language, e.AnswerText, e.EstimatedTokensSaved
        FROM AIAssistant.FaqEntry AS e
        WHERE e.Id = @Id AND e.Status = 2 AND e.PortalCode = @PortalCode AND e.Language = @Language;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

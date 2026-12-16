-- AIAssistant script 031: feedback-driven FAQ learning (owner request 2026-12-15): the thumbs up and down a user gives an answer now count on the question statistic (and on the FAQ entry that gave the answer), so a
-- question that users like is learned into the FAQ sooner and a question they dislike is never learned. Staff see the effect on the AI Feedback page (script 032, 033).
--   AIAssistant.QuestionStat   + ThumbsUpCount, ThumbsDownCount (bigint, the number of users whose CURRENT rating of an answer to this question is up or down; the row stays free of user, account and organization).
--                              + HasFeedback (bit, 1 while either count is above 0: the filter of IX_QuestionStat_Feedback, because a filtered index cannot use OR).
--   AIAssistant.FaqEntry       + ThumbsUpCount, ThumbsDownCount (the same counts for the answers the entry gave) and FeedbackFlaggedAt (set when a thumbs down moved an Active entry to Needs Review; staff
--                                see the entry in the Needs Review status of the AI FAQ page and answer it there; it is never retired automatically).
--   AIAssistant.ConversationMessage + RoutePath (the page the answer was given on), FaqEntryId (the FAQ entry that gave the answer; NULL for a model answer) and QuestionTracked (1 when the question of the answer was
--                                counted in the question statistics, so only such an answer counts a thumb there). They hold no chat text and go with the message when the retention job removes it.
--   AIAssistant.usp_Chat_Manage        re-created (CREATE OR ALTER): ActionId 2 stores RoutePath, FaqEntryId and QuestionTracked with an assistant message; ActionId 11 also returns PreviousRating (the rating the user
--                                had before, 0 none) read in the same statement that changes it, so a counter never drifts; NEW ActionId 13 reads the question behind a rated answer.
--   AIAssistant.usp_QuestionStat_Manage re-created: ActionIds 4 and 5 also return ThumbsUpCount and ThumbsDownCount; NEW ActionId 7 records the feedback of one rated answer (moves the counters, flags the FAQ entry).
--   Indexes: IX_QuestionStat_ThumbsUp (the automatic FAQ job reads the liked questions), IX_QuestionStat_Feedback (the Questions list of the AI Feedback page), IX_FaqEntry_FeedbackFlagged (the flagged count).
-- The learning numbers are SETTINGS OF THE AI CHAT (AIChat:FaqLearnMinThumbsUp, default 2, clamped 1 to 50, edited on the AI Settings page like FaqAutoLearnMinAsks): they live in the code and appsettings, not in
-- AIAssistant.Setting, so this script seeds no setting row.
-- Depends on: 006, 009, 016, 019. Safe to run more than once. Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'AIAssistant.QuestionStat', N'ThumbsUpCount') IS NULL
    ALTER TABLE AIAssistant.QuestionStat ADD ThumbsUpCount bigint NOT NULL CONSTRAINT DF_QuestionStat_ThumbsUpCount DEFAULT (0);
GO
IF COL_LENGTH(N'AIAssistant.QuestionStat', N'ThumbsDownCount') IS NULL
    ALTER TABLE AIAssistant.QuestionStat ADD ThumbsDownCount bigint NOT NULL CONSTRAINT DF_QuestionStat_ThumbsDownCount DEFAULT (0);
GO
IF COL_LENGTH(N'AIAssistant.QuestionStat', N'HasFeedback') IS NULL
    ALTER TABLE AIAssistant.QuestionStat ADD HasFeedback bit NOT NULL CONSTRAINT DF_QuestionStat_HasFeedback DEFAULT (0);
GO
IF COL_LENGTH(N'AIAssistant.FaqEntry', N'ThumbsUpCount') IS NULL
    ALTER TABLE AIAssistant.FaqEntry ADD ThumbsUpCount bigint NOT NULL CONSTRAINT DF_FaqEntry_ThumbsUpCount DEFAULT (0);
GO
IF COL_LENGTH(N'AIAssistant.FaqEntry', N'ThumbsDownCount') IS NULL
    ALTER TABLE AIAssistant.FaqEntry ADD ThumbsDownCount bigint NOT NULL CONSTRAINT DF_FaqEntry_ThumbsDownCount DEFAULT (0);
GO
IF COL_LENGTH(N'AIAssistant.FaqEntry', N'FeedbackFlaggedAt') IS NULL
    ALTER TABLE AIAssistant.FaqEntry ADD FeedbackFlaggedAt datetime2 NULL;
GO
IF COL_LENGTH(N'AIAssistant.ConversationMessage', N'RoutePath') IS NULL
    ALTER TABLE AIAssistant.ConversationMessage ADD RoutePath nvarchar(200) NULL;
GO
IF COL_LENGTH(N'AIAssistant.ConversationMessage', N'FaqEntryId') IS NULL
    ALTER TABLE AIAssistant.ConversationMessage ADD FaqEntryId int NULL;
GO
IF COL_LENGTH(N'AIAssistant.ConversationMessage', N'QuestionTracked') IS NULL
    ALTER TABLE AIAssistant.ConversationMessage ADD QuestionTracked bit NOT NULL CONSTRAINT DF_ConversationMessage_QuestionTracked DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ConversationMessage_FaqEntry')
    ALTER TABLE AIAssistant.ConversationMessage ADD CONSTRAINT FK_ConversationMessage_FaqEntry FOREIGN KEY (FaqEntryId) REFERENCES AIAssistant.FaqEntry (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_QuestionStat_Thumbs')
    ALTER TABLE AIAssistant.QuestionStat ADD CONSTRAINT CK_QuestionStat_Thumbs CHECK (ThumbsUpCount >= 0 AND ThumbsDownCount >= 0 AND (HasFeedback = 1 OR (ThumbsUpCount = 0 AND ThumbsDownCount = 0)));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FaqEntry_Thumbs')
    ALTER TABLE AIAssistant.FaqEntry ADD CONSTRAINT CK_FaqEntry_Thumbs CHECK (ThumbsUpCount >= 0 AND ThumbsDownCount >= 0);
GO

-- the automatic FAQ job reads the questions users liked (a small set: a row enters only after a thumb); the Questions list of the AI Feedback page reads the rows that hold any thumb, newest asked first;
-- the flagged count reads the entries a thumbs down sent to review. All three are filtered, so they stay small and cost nothing for the rows without feedback.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_ThumbsUp' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_ThumbsUp ON AIAssistant.QuestionStat (ThumbsUpCount DESC, Id DESC) INCLUDE (ThumbsDownCount, AskCount, PortalCode, PromotedFaqId, IsDismissed) WHERE ThumbsUpCount > 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_QuestionStat_Feedback' AND object_id = OBJECT_ID(N'AIAssistant.QuestionStat'))
    CREATE INDEX IX_QuestionStat_Feedback ON AIAssistant.QuestionStat (LastAskedAt DESC, Id DESC) INCLUDE (PortalCode, Language, RoutePath, PromotedFaqId, AskCount, ThumbsUpCount, ThumbsDownCount) WHERE HasFeedback = 1;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FaqEntry_FeedbackFlagged' AND object_id = OBJECT_ID(N'AIAssistant.FaqEntry'))
    CREATE INDEX IX_FaqEntry_FeedbackFlagged ON AIAssistant.FaqEntry (PortalCode, Status) WHERE FeedbackFlaggedAt IS NOT NULL;
GO

-- ======================================================================================================================================================
-- usp_Chat_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_Chat_Manage re-created (CREATE OR ALTER) from the text of script 016 with every action unchanged except the three below; script 016 is not edited. Safe to run more than once. Depends on 006, 016 and this script.
-- @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two), 3 = RESERVED (Three), 4 = the last @PageSize messages (Four), 5 = the user's conversations (Five),
--   6 = the model calls of today (Six), 7 = the FAQ answers of today (Seven), 8 = the models the user can pick (Eight), 9 = rename (Nine), 10 = archive (Ten), 11 = the thumbs (Eleven), 12 = star or unstar (Twelve),
--   13 = NEW (Thirteen): the question behind a rated answer, for the feedback learning. @MessageId (the rated answer), @UserId and @AccountId (the owner predicate of action 11). One row, or none when the
--       answer is not an assistant message of the user's own chat or no user message comes before it: MessageId, Language (the chat language), QuestionText (the user message right before the answer), RoutePath,
--       FaqEntryId (NULL for a model answer), QuestionTracked, IsFirstTurn (1 when that user message opens the conversation: only a first message is counted in the question statistics).
-- CHANGED: 2 = add a message: the new optional @RoutePath, @FaqEntryId and @QuestionTracked are stored with an ASSISTANT message only (ignored for a user message);
--          11 = the thumbs: the result is now Affected and PreviousRating (0 = the user had no rating; the value is read by the same UPDATE or DELETE that changes the row, through OUTPUT, so two quick clicks
--               cannot make the counters drift). @Rating 0 still removes the rating.
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation, PK_ConversationMessage, UQ_MessageFeedback_MessageUser.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Chat_Manage
    @ActionId       int,
    @ConversationId bigint        = NULL,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @Language       nvarchar(10)  = NULL,
    @Title          nvarchar(200) = NULL,
    @Role           tinyint       = NULL,
    @Content        nvarchar(max) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @CredentialId   int           = NULL,
    @ChoicesJson    nvarchar(max) = NULL,
    @ExtrasJson     nvarchar(max) = NULL,
    @MessageId      bigint        = NULL,
    @Rating         tinyint       = NULL,
    @Search         nvarchar(100) = NULL,
    @IsFavorite     bit           = NULL,
    @FavoritesOnly  bit           = NULL,
    @RoutePath      nvarchar(200) = NULL,
    @FaqEntryId     int           = NULL,
    @QuestionTracked bit          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 2026-12-14 history and feedback: 5 = the list skips archived chats and filters by @Search (a part of the title); 4 = the messages come with the user's own @Rating of each answer and an archived chat is not read;
    -- 9 = rename a chat (@Title), 10 = archive a chat (hide it from the history), 11 = save the thumbs of the user for an answer (@Rating 1 or 2, @Title holds the optional reason; @Rating 0 removes it).
    -- 2026-12-14 favorites: 5 = the list returns IsFavorite and MessageCount, puts the favorites first and, with @FavoritesOnly = 1, lists only them; 12 = star or unstar the user's own chat (@IsFavorite).
    -- 9 to 11 act only on the user's own chat of the account (the owner predicate of action 2) and return Affected (1 or 0).
    IF @ActionId = 1        -- start a conversation
    BEGIN
        INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES (@AccountId, @UserId, @Language, @Title);
        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 2   -- add a message to the user's own conversation (an assistant message may carry the choice it offers)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewMessageId bigint;
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId)
            BEGIN
                INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content, ChoicesJson, ExtrasJson, RoutePath, FaqEntryId, QuestionTracked)
                VALUES (@ConversationId, @Role, @Content, CASE WHEN @Role = 2 THEN @ChoicesJson END, CASE WHEN @Role = 2 THEN @ExtrasJson END,
                        CASE WHEN @Role = 2 THEN @RoutePath END, CASE WHEN @Role = 2 THEN @FaqEntryId END, CASE WHEN @Role = 2 AND @QuestionTracked = 1 THEN 1 ELSE 0 END);
                SET @NewMessageId = CAST(SCOPE_IDENTITY() AS bigint);
                UPDATE AIAssistant.Conversation SET LastMessageAt = SYSUTCDATETIME() WHERE Id = @ConversationId;
            END;
            COMMIT TRANSACTION;
            SELECT @NewMessageId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Chat text is removed only by the retention job; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- last messages of the user's own conversation, oldest first
        SELECT m.Id, m.Role, m.Content, m.CreatedAt, m.ChoicesJson, m.ExtrasJson, fb.Rating
        FROM (SELECT TOP (@PageSize) x.Id, x.Role, x.Content, x.CreatedAt, x.ChoicesJson, x.ExtrasJson
              FROM AIAssistant.ConversationMessage AS x
              INNER JOIN AIAssistant.Conversation AS c ON c.Id = x.ConversationId AND c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0
              WHERE x.ConversationId = @ConversationId ORDER BY x.Id DESC) AS m
             LEFT JOIN AIAssistant.MessageFeedback AS fb ON fb.MessageId = m.Id AND fb.UserId = @UserId
        ORDER BY m.Id;
    ELSE IF @ActionId = 5   -- the user's conversations: one page, then the total count
    BEGIN
        SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt, c.IsFavorite,
               (SELECT COUNT(1) FROM AIAssistant.ConversationMessage AS m WHERE m.ConversationId = c.Id) AS MessageCount
        FROM AIAssistant.Conversation AS c
        WHERE c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0 AND (@Search IS NULL OR CHARINDEX(@Search, c.Title) > 0) AND (ISNULL(@FavoritesOnly, 0) = 0 OR c.IsFavorite = 1)   -- one user's own chats: a few hundred rows at most, read by IX_Conversation_User
        ORDER BY c.IsFavorite DESC, c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.Conversation WHERE UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0 AND (@Search IS NULL OR CHARINDEX(@Search, Title) > 0) AND (ISNULL(@FavoritesOnly, 0) = 0 OR IsFavorite = 1);
    END
    ELSE IF @ActionId = 6   -- the model calls made today (UTC) by the user and by the account, for the per-day limits
    BEGIN
        DECLARE @DayStart datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
        SELECT (SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId = @UserId AND CreatedAt >= @DayStart AND Source = 1) AS UserCalls,
               (SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE AccountId = @AccountId AND CreatedAt >= @DayStart AND Source = 1) AS AccountCalls;
    END
    ELSE IF @ActionId = 7   -- the answers from the FAQ that the user received today (UTC), for the per-day FAQ limit
    BEGIN
        DECLARE @FaqDayStart datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
        SELECT COUNT(1) AS UserFaqAnswers FROM AIAssistant.AssistantRequest WHERE UserId = @UserId AND CreatedAt >= @FaqDayStart AND Source = 2;
    END
    ELSE IF @ActionId = 8   -- the models the signed-in user can pick for the account of the resolved key
    BEGIN
        -- @AccountId comes from usp_Access_Resolve (never from the request); @CredentialId is accepted and ignored (script 052). The models of ALL the usable keys of the account, at most 20 rows;
        -- the default model is always among them; shown smallest first, then by provider.
        SELECT x.ModelId AS Id, x.DisplayName, x.SizeTier, x.IsDefault, x.ProviderName
        FROM (SELECT TOP (20) a.ModelId, a.DisplayName, a.SizeTier, a.IsDefault, a.ProviderName
              FROM AIAssistant.fn_AccountModel_AllowedAll(@AccountId) AS a
              ORDER BY a.IsDefault DESC, ISNULL(a.SizeTier, 255), a.ProviderName, a.DisplayName, a.ModelId) AS x
        ORDER BY ISNULL(x.SizeTier, 255), x.ProviderName, x.DisplayName, x.ModelId;
    END
    ELSE IF @ActionId = 9   -- rename the user's own chat
    BEGIN
        UPDATE AIAssistant.Conversation SET Title = @Title WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Affected;
    END
    ELSE IF @ActionId = 10  -- archive (remove from the history) the user's own chat; the text goes with the retention job
    BEGIN
        UPDATE AIAssistant.Conversation SET IsDeleted = 1 WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Affected;
    END
    ELSE IF @ActionId = 11  -- the thumbs of the user for an assistant answer of the user's own chat
    BEGIN
        DECLARE @OwnAnswer bit = CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.ConversationMessage AS m INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId
                                                   WHERE m.Id = @MessageId AND m.Role = 2 AND c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0) THEN 1 ELSE 0 END;
        -- the rating the user had before is read by the statement that changes the row (OUTPUT deleted), so the counters that follow this call are moved by the true difference
        DECLARE @PreviousRatings TABLE (Rating tinyint NOT NULL);
        IF @OwnAnswer = 0
            SELECT CAST(0 AS int) AS Affected, CAST(0 AS int) AS PreviousRating;
        ELSE IF @Rating = 0
        BEGIN
            DELETE FROM AIAssistant.MessageFeedback OUTPUT deleted.Rating INTO @PreviousRatings WHERE MessageId = @MessageId AND UserId = @UserId;
            SELECT CAST(1 AS int) AS Affected, CAST(ISNULL((SELECT TOP (1) p.Rating FROM @PreviousRatings AS p), 0) AS int) AS PreviousRating;
        END
        ELSE
        BEGIN
            UPDATE AIAssistant.MessageFeedback SET Rating = @Rating, Comment = CASE WHEN @Rating = 2 THEN @Title END, UpdatedAt = SYSUTCDATETIME()
            OUTPUT deleted.Rating INTO @PreviousRatings WHERE MessageId = @MessageId AND UserId = @UserId;
            IF @@ROWCOUNT = 0
                INSERT INTO AIAssistant.MessageFeedback (MessageId, UserId, Rating, Comment) VALUES (@MessageId, @UserId, @Rating, CASE WHEN @Rating = 2 THEN @Title END);
            SELECT CAST(1 AS int) AS Affected, CAST(ISNULL((SELECT TOP (1) p.Rating FROM @PreviousRatings AS p), 0) AS int) AS PreviousRating;
        END
    END
    ELSE IF @ActionId = 12  -- star or unstar the user's own chat
    BEGIN
        UPDATE AIAssistant.Conversation SET IsFavorite = ISNULL(@IsFavorite, 0) WHERE Id = @ConversationId AND UserId = @UserId AND AccountId = @AccountId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Affected;
    END
    ELSE IF @ActionId = 13  -- the question behind a rated answer (the owner predicate of action 11; no row when the answer is not the user's own or no user message comes before it)
        SELECT TOP (1) m.Id AS MessageId, c.Language, q.Content AS QuestionText, m.RoutePath, m.FaqEntryId, m.QuestionTracked,
               CAST(CASE WHEN NOT EXISTS (SELECT 1 FROM AIAssistant.ConversationMessage AS f WHERE f.ConversationId = m.ConversationId AND f.Id < q.Id) THEN 1 ELSE 0 END AS bit) AS IsFirstTurn
        FROM AIAssistant.ConversationMessage AS m
        INNER JOIN AIAssistant.Conversation AS c ON c.Id = m.ConversationId AND c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0
        CROSS APPLY (SELECT TOP (1) x.Id, x.Content FROM AIAssistant.ConversationMessage AS x WHERE x.ConversationId = m.ConversationId AND x.Role = 1 AND x.Id < m.Id ORDER BY x.Id DESC) AS q
        WHERE m.Id = @MessageId AND m.Role = 2;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_QuestionStat_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_QuestionStat_Manage re-created (CREATE OR ALTER) from the text of script 019 with every action unchanged except the three below; script 019 is not edited. Safe to run more than once. Depends on 009, 019 and this script.
-- @ActionId, in ascending order with no gaps: 1 = record one asked question (One), 2 = dismiss or restore (Two), 3 = RESERVED (Three), 4 = get one row (Four), 5 = list (Five), 6 = promote to a Draft FAQ entry (Six),
--   7 = NEW (Seven): record the feedback of ONE rated answer. @PreviousRating (0 none, 1 up, 2 down) and @Rating (0 removed, 1 up, 2 down) are the rating the user had and has now; the counters move by the difference, so
--       the thumbs of one user on one answer count once, a changed rating moves the count and a removed rating takes it back (a counter never goes below 0). Two independent updates in ONE transaction:
--       (a) when @QuestionKeyHex is given: the QuestionStat row of (@PortalCode, @RoutePath, @Language, key) gets ThumbsUpCount and ThumbsDownCount moved; the row is NEVER created here (a question the chat did not
--           count, for example one that looks personal, has no row and keeps none), and a page route that is not in the Published catalog is read as NULL exactly as ActionId 1 does;
--       (b) when @FeedbackFaqId is given (the answer came from that FAQ entry): its ThumbsUpCount and ThumbsDownCount move too and, when the new rating is 2 and the entry is Active (Status 2), it moves to Needs Review (Status 3)
--           and FeedbackFlaggedAt is set, so staff look at it; an entry in any other status keeps its status and is never retired here.
--       One row: StatRowsUpdated (0 or 1), FaqRowsUpdated (0 or 1), FaqFlagged (1 when this call moved the entry to Needs Review). Nothing changes (all 0) when the rating did not change.
-- CHANGED: 4 and 5 also return ThumbsUpCount and ThumbsDownCount.
-- Indexes used: UX_QuestionStat_Scope_Key (ActionId 7), PK_FaqEntry, UX_KnowledgeVersion_OnePublished and UX_KnowledgePage_Version_Route (the route check).
GO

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
    @SortDescending  bit            = 0,
    @FeedbackFaqId   int            = NULL,
    @PreviousRating  tinyint        = NULL,
    @Rating          tinyint        = NULL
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
               s.IsDismissed, s.DismissedBy, s.DismissedAt, s.ThumbsUpCount, s.ThumbsDownCount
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
                   s.FaqHitCount, s.FirstAskedAt, s.LastAskedAt, s.PromotedFaqId, s.IsDismissed, s.ThumbsUpCount, s.ThumbsDownCount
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
               s.FaqHitCount, s.FirstAskedAt, s.LastAskedAt, s.PromotedFaqId, s.IsDismissed, s.ThumbsUpCount, s.ThumbsDownCount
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
    ELSE IF @ActionId = 7   -- record the feedback of one rated answer
    BEGIN
        BEGIN TRY
            DECLARE @OldRating tinyint = ISNULL(@PreviousRating, 0), @NewRating tinyint = ISNULL(@Rating, 0);
            DECLARE @UpDelta int = (CASE WHEN @NewRating = 1 THEN 1 ELSE 0 END) - (CASE WHEN @OldRating = 1 THEN 1 ELSE 0 END);
            DECLARE @DownDelta int = (CASE WHEN @NewRating = 2 THEN 1 ELSE 0 END) - (CASE WHEN @OldRating = 2 THEN 1 ELSE 0 END);
            DECLARE @FlagNow bit = CASE WHEN @NewRating = 2 AND @OldRating <> 2 THEN 1 ELSE 0 END;
            DECLARE @StatRowsUpdated int = 0, @FaqRowsUpdated int = 0;
            DECLARE @FlagLog TABLE (Flagged int NOT NULL);
            DECLARE @FeedbackKey binary(32) = TRY_CONVERT(binary(32), @QuestionKeyHex, 2);

            IF @UpDelta <> 0 OR @DownDelta <> 0
            BEGIN
                IF @FeedbackKey IS NOT NULL AND @RoutePath IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id
                                                                                     WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND p.RoutePath = @RoutePath)
                    SET @RoutePath = NULL;

                BEGIN TRANSACTION;
                IF @FeedbackKey IS NOT NULL
                BEGIN
                    -- the row is never created here: a question the chat did not count has no row and keeps none
                    UPDATE AIAssistant.QuestionStat
                    SET ThumbsUpCount = CASE WHEN ThumbsUpCount + @UpDelta < 0 THEN 0 ELSE ThumbsUpCount + @UpDelta END,
                        ThumbsDownCount = CASE WHEN ThumbsDownCount + @DownDelta < 0 THEN 0 ELSE ThumbsDownCount + @DownDelta END,
                        HasFeedback = CASE WHEN (CASE WHEN ThumbsUpCount + @UpDelta < 0 THEN 0 ELSE ThumbsUpCount + @UpDelta END) + (CASE WHEN ThumbsDownCount + @DownDelta < 0 THEN 0 ELSE ThumbsDownCount + @DownDelta END) > 0 THEN 1 ELSE 0 END
                    WHERE PortalCode = @PortalCode AND Language = @Language AND QuestionKey = @FeedbackKey AND (RoutePath = @RoutePath OR (RoutePath IS NULL AND @RoutePath IS NULL));
                    SET @StatRowsUpdated = @@ROWCOUNT;
                END;

                IF @FeedbackFaqId IS NOT NULL
                BEGIN
                    -- every expression of the SET list reads the row as it was before the update, so Status 2 here means "was Active"
                    UPDATE AIAssistant.FaqEntry
                    SET ThumbsUpCount = CASE WHEN ThumbsUpCount + @UpDelta < 0 THEN 0 ELSE ThumbsUpCount + @UpDelta END,
                        ThumbsDownCount = CASE WHEN ThumbsDownCount + @DownDelta < 0 THEN 0 ELSE ThumbsDownCount + @DownDelta END,
                        FeedbackFlaggedAt = CASE WHEN @FlagNow = 1 AND Status = 2 THEN SYSUTCDATETIME() ELSE FeedbackFlaggedAt END,
                        Status = CASE WHEN @FlagNow = 1 AND Status = 2 THEN CAST(3 AS tinyint) ELSE Status END
                    OUTPUT CASE WHEN @FlagNow = 1 AND deleted.Status = 2 THEN 1 ELSE 0 END INTO @FlagLog
                    WHERE Id = @FeedbackFaqId;
                    SET @FaqRowsUpdated = @@ROWCOUNT;
                END;
                COMMIT TRANSACTION;
            END;
            SELECT @StatRowsUpdated AS StatRowsUpdated, @FaqRowsUpdated AS FaqRowsUpdated, ISNULL((SELECT MAX(f.Flagged) FROM @FlagLog AS f), 0) AS FaqFlagged;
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

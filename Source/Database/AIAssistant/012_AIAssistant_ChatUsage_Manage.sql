-- AIAssistant.usp_Chat_Manage and AIAssistant.usp_Usage_Manage: the Phase 1 chat (no tools) and the usage record. Safe to run more than once. Depends on 002, 006, 010.
--
-- AIAssistant.usp_Chat_Manage: a user's own conversations. A user can only ever read or add to a conversation of their own (the owner is checked in SQL).
-- @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two: returns NULL when the conversation is not the user's),
--   3 = RESERVED (Three; chat text is removed only by the retention job: the action ends in THROW),
--   4 = get the last @PageSize messages of a conversation, oldest first (Four), 5 = list the user's conversations (Five): one page, newest first, then the total count.
-- Indexes used: IX_Conversation_User, IX_ConversationMessage_Conversation.
--
-- AIAssistant.usp_Usage_Manage: the per-call usage record.
-- @ActionId, in ascending order with no gaps: 1 = record one model call (DefaultNumber.One): computes the weighted tokens from AIAssistant.TokenWeight (the model's row,
--   else the default row) and the cost from the latest AIAssistant.ModelPrice not after today (NULL when the model has no price), stores the AssistantRequest row and, when
--   the weighted tokens are above zero, debits every applicable budget through usp_TokenBudget_Manage ActionId 6 in the same transaction; the weights never come from the caller,
--   2 = RESERVED (Two; usage rows are never changed), 3 = RESERVED (Three; never deleted: they are kept UsageRetentionYears), 4 = get one request (Four),
--   5 = list the usage (Five): one page, newest first, then the total count (filters: account, user, key source, from/to date).
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId.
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
    @PageSize       int           = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- start a conversation
    BEGIN
        INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES (@AccountId, @UserId, @Language, @Title);
        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 2   -- add a message to the user's own conversation
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @MessageId bigint;
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId)
            BEGIN
                INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content) VALUES (@ConversationId, @Role, @Content);
                SET @MessageId = CAST(SCOPE_IDENTITY() AS bigint);
                UPDATE AIAssistant.Conversation SET LastMessageAt = SYSUTCDATETIME() WHERE Id = @ConversationId;
            END;
            COMMIT TRANSACTION;
            SELECT @MessageId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Chat text is removed only by the retention job; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- last messages of the user's own conversation, oldest first
        SELECT m.Id, m.Role, m.Content, m.CreatedAt
        FROM (SELECT TOP (@PageSize) x.Id, x.Role, x.Content, x.CreatedAt
              FROM AIAssistant.ConversationMessage AS x
              INNER JOIN AIAssistant.Conversation AS c ON c.Id = x.ConversationId AND c.UserId = @UserId
              WHERE x.ConversationId = @ConversationId ORDER BY x.Id DESC) AS m
        ORDER BY m.Id;
    ELSE IF @ActionId = 5   -- the user's conversations: one page, then the total count
    BEGIN
        SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt
        FROM AIAssistant.Conversation AS c
        WHERE c.UserId = @UserId AND (@AccountId IS NULL OR c.AccountId = @AccountId)
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.Conversation WHERE UserId = @UserId AND (@AccountId IS NULL OR AccountId = @AccountId);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Usage_Manage
    @ActionId         int,
    @RequestId        bigint        = NULL,
    @ConversationId   bigint        = NULL,
    @AccountId        int           = NULL,
    @UserId           int           = NULL,
    @DioceseId        int           = NULL,
    @ParishId         int           = NULL,
    @CredentialId     int           = NULL,
    @KeySource        tinyint       = NULL,
    @ProviderId       int           = NULL,
    @ModelId          int           = NULL,
    @InputTokens      bigint        = NULL,
    @OutputTokens     bigint        = NULL,
    @CacheReadTokens  bigint        = NULL,
    @CacheWriteTokens bigint        = NULL,
    @LatencyMs        int           = NULL,
    @Outcome          tinyint       = NULL,
    @ErrorCode        nvarchar(50)  = NULL,
    @IsEstimated      bit           = NULL,
    @DateFrom         datetime2     = NULL,
    @DateTo           datetime2     = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- record one model call
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @In bigint = ISNULL(@InputTokens, 0), @Out bigint = ISNULL(@OutputTokens, 0), @CacheRead bigint = ISNULL(@CacheReadTokens, 0), @CacheWrite bigint = ISNULL(@CacheWriteTokens, 0);
            DECLARE @WIn decimal(9, 4), @WOut decimal(9, 4), @WCw decimal(9, 4), @WCr decimal(9, 4);
            SELECT TOP (1) @WIn = InputWeight, @WOut = OutputWeight, @WCw = CacheWriteWeight, @WCr = CacheReadWeight
            FROM AIAssistant.TokenWeight WHERE ModelId = @ModelId OR ModelId IS NULL ORDER BY CASE WHEN ModelId IS NULL THEN 1 ELSE 0 END;
            DECLARE @Weighted bigint = CAST(CEILING(@In * ISNULL(@WIn, 1) + @Out * ISNULL(@WOut, 1) + @CacheWrite * ISNULL(@WCw, 1) + @CacheRead * ISNULL(@WCr, 0.1)) AS bigint);

            DECLARE @Cost decimal(18, 6) = (SELECT TOP (1) (@In * mp.InputPerMillion + @Out * mp.OutputPerMillion + @CacheRead * ISNULL(mp.CacheReadPerMillion, mp.InputPerMillion)
                                                           + @CacheWrite * ISNULL(mp.CacheWritePerMillion, mp.InputPerMillion)) / 1000000.0
                                            FROM AIAssistant.ModelPrice AS mp WHERE mp.ModelId = @ModelId AND mp.EffectiveFrom <= CAST(SYSUTCDATETIME() AS date) ORDER BY mp.EffectiveFrom DESC);

            INSERT INTO AIAssistant.AssistantRequest (ConversationId, AccountId, UserId, CredentialId, KeySource, IsBillable, ProviderId, ModelId, InputTokens, OutputTokens,
                                                      CacheReadTokens, CacheWriteTokens, WeightedTokens, Cost, LatencyMs, Outcome, ErrorCode, IsEstimated)
            VALUES (@ConversationId, @AccountId, @UserId, @CredentialId, @KeySource, CASE WHEN @KeySource = 1 THEN 1 ELSE 0 END, @ProviderId, @ModelId, @In, @Out, @CacheRead, @CacheWrite,
                    @Weighted, @Cost, @LatencyMs, @Outcome, @ErrorCode, ISNULL(@IsEstimated, 0));
            DECLARE @NewId bigint = CAST(SCOPE_IDENTITY() AS bigint);

            DECLARE @Debited TABLE (BudgetId int NOT NULL, ScopeType tinyint NOT NULL, BalanceTokens bigint NOT NULL, PeriodGrantedTokens bigint NOT NULL, WarnAtPercent tinyint NOT NULL);
            IF @Weighted > 0 AND @CredentialId IS NOT NULL
                INSERT INTO @Debited (BudgetId, ScopeType, BalanceTokens, PeriodGrantedTokens, WarnAtPercent)
                EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 6, @DioceseId = @DioceseId, @ParishId = @ParishId, @CredentialId = @CredentialId, @KeySource = @KeySource,
                                                        @WeightedTokens = @Weighted, @RequestId = @NewId;
            COMMIT TRANSACTION;

            SELECT @NewId AS RequestId, @Weighted AS WeightedTokens, @Cost AS Cost;
            SELECT BudgetId, ScopeType, BalanceTokens, PeriodGrantedTokens, WarnAtPercent FROM @Debited ORDER BY ScopeType, BudgetId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- reserved
        THROW 50003, 'Usage rows are never changed; ActionId 2 is reserved.', 1;
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Usage rows are never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one request
        SELECT r.Id, r.ConversationId, r.AccountId, r.UserId, r.CredentialId, r.KeySource, r.IsBillable, r.ProviderId, r.ModelId, r.InputTokens, r.OutputTokens, r.CacheReadTokens,
               r.CacheWriteTokens, r.WeightedTokens, r.Cost, r.LatencyMs, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt
        FROM AIAssistant.AssistantRequest AS r WHERE r.Id = @RequestId;
    ELSE IF @ActionId = 5   -- usage list: one page, then the total count
    BEGIN
        -- page the keys first, then join the names of the 20 rows of the page only (a deep page must not join every skipped row)
        ;WITH Page AS
        (
            SELECT r.Id, r.WeightedTokens, r.CreatedAt
            FROM AIAssistant.AssistantRequest AS r
            WHERE (@AccountId IS NULL OR r.AccountId = @AccountId) AND (@UserId IS NULL OR r.UserId = @UserId) AND (@KeySource IS NULL OR r.KeySource = @KeySource)
              AND (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
            ORDER BY CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 1 THEN r.WeightedTokens END DESC,
                     CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 0 THEN r.WeightedTokens END ASC,
                     CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                     CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN r.CreatedAt END DESC,
                     r.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT r.Id, r.AccountId, r.UserId, LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS UserName, r.KeySource, r.IsBillable, pr.Name AS ProviderName, m.ModelCode,
               r.InputTokens, r.OutputTokens, r.CacheReadTokens, r.CacheWriteTokens, r.WeightedTokens, r.Cost, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt
        FROM Page AS pg
        INNER JOIN AIAssistant.AssistantRequest AS r ON r.Id = pg.Id
        LEFT JOIN dbo.UserDetails AS u ON u.Id = r.UserId
        LEFT JOIN AIAssistant.Provider AS pr ON pr.Id = r.ProviderId
        LEFT JOIN AIAssistant.Model AS m ON m.Id = r.ModelId
        ORDER BY CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 1 THEN pg.WeightedTokens END DESC,
                 CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 0 THEN pg.WeightedTokens END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN pg.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN pg.CreatedAt END DESC,
                 pg.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.AssistantRequest AS r
        WHERE (@AccountId IS NULL OR r.AccountId = @AccountId) AND (@UserId IS NULL OR r.UserId = @UserId) AND (@KeySource IS NULL OR r.KeySource = @KeySource)
          AND (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

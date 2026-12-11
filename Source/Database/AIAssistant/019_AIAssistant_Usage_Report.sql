-- AIAssistant.usp_Usage_Manage, step 19: the AI Usage page of the Acutis portal (menu feature 21). Safe to run more than once. Depends on 002, 003, 006, 010, 012.
-- Script 012 created this procedure; this script re-creates it (CREATE OR ALTER) with every action of 012 unchanged and two additions, so no applied script is edited:
--   * ActionId 5 (the usage list) also returns the account name and accepts two more filters: @ModelId and @Outcome (1 OK, 2 Error, 3 Blocked). The old callers pass neither, so
--     their result is the same as before (plus the AccountName and TenantType columns).
--   * ActionId 6 (new) = the usage summary of a date range, one row per account (set based, one GROUP BY), see below.
-- The usage row never holds chat text, so nothing here can return chat text.
--
-- @ActionId, in ascending order with no gaps: 1 = record one model call (DefaultNumber.One), 2 = RESERVED (Two; usage rows are never changed), 3 = RESERVED (Three; usage rows are
--   never deleted), 4 = get one request (Four), 5 = list the usage (Five): one page, newest first by default, then the total count (filters: account, user, key source, model,
--   outcome, from/to date; @DateTo is exclusive), 6 = usage summary (Six): one page of accounts with their requests, weighted tokens, input and output tokens, cost and the number of
--   requests with no cost (the model had no price row), searched by account name prefix, sorted by AccountName, Requests, WeightedTokens or Cost (default WeightedTokens, highest first),
--   then the total count of accounts, then ONE row with the totals of all matching accounts (not only the page). A request is counted for the account that made it.
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId and the new IX_AssistantRequest_CreatedAt (the date range of the summary and of an unfiltered list).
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
    @Search           nvarchar(100) = NULL,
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
        -- page the keys first, then join the names of the rows of the page only (a deep page must not join every skipped row)
        ;WITH Page AS
        (
            SELECT r.Id, r.WeightedTokens, r.CreatedAt
            FROM AIAssistant.AssistantRequest AS r
            WHERE (@AccountId IS NULL OR r.AccountId = @AccountId) AND (@UserId IS NULL OR r.UserId = @UserId) AND (@KeySource IS NULL OR r.KeySource = @KeySource)
              AND (@ModelId IS NULL OR r.ModelId = @ModelId) AND (@Outcome IS NULL OR r.Outcome = @Outcome)
              AND (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
            ORDER BY CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 1 THEN r.WeightedTokens END DESC,
                     CASE WHEN @SortBy = N'WeightedTokens' AND @SortDescending = 0 THEN r.WeightedTokens END ASC,
                     CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                     CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN r.CreatedAt END DESC,
                     r.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT r.Id, r.AccountId, ISNULL(ap.Name, ad.Name) AS AccountName, a.TenantType, r.UserId, LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS UserName, r.KeySource, r.IsBillable,
               pr.Name AS ProviderName, m.ModelCode, r.InputTokens, r.OutputTokens, r.CacheReadTokens, r.CacheWriteTokens, r.WeightedTokens, r.Cost, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt
        FROM Page AS pg
        INNER JOIN AIAssistant.AssistantRequest AS r ON r.Id = pg.Id
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = r.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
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
          AND (@ModelId IS NULL OR r.ModelId = @ModelId) AND (@Outcome IS NULL OR r.Outcome = @Outcome)
          AND (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- usage summary per account for a date range
    BEGIN
        DECLARE @Agg TABLE (AccountId int NOT NULL PRIMARY KEY, TenantType tinyint NULL, AccountName nvarchar(500) NULL, Requests bigint NOT NULL, WeightedTokens bigint NOT NULL,
                            InputTokens bigint NOT NULL, OutputTokens bigint NOT NULL, Cost decimal(18, 6) NULL, UnpricedRequests bigint NOT NULL);

        INSERT INTO @Agg (AccountId, TenantType, AccountName, Requests, WeightedTokens, InputTokens, OutputTokens, Cost, UnpricedRequests)
        SELECT t.AccountId, a.TenantType, ISNULL(ap.Name, ad.Name), t.Requests, t.WeightedTokens, t.InputTokens, t.OutputTokens, t.Cost, t.UnpricedRequests
        FROM (SELECT r.AccountId, COUNT_BIG(1) AS Requests, SUM(r.WeightedTokens) AS WeightedTokens, SUM(r.InputTokens) AS InputTokens, SUM(r.OutputTokens) AS OutputTokens,
                     SUM(r.Cost) AS Cost, SUM(CASE WHEN r.Cost IS NULL THEN 1 ELSE 0 END) AS UnpricedRequests
              FROM AIAssistant.AssistantRequest AS r
              WHERE (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
              GROUP BY r.AccountId) AS t
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = t.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE @Search IS NULL OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%';

        -- an unknown or missing sort column falls back to the default order: weighted tokens, highest first
        DECLARE @Col nvarchar(50) = CASE WHEN @SortBy IN (N'AccountName', N'Requests', N'Cost', N'WeightedTokens') THEN @SortBy ELSE N'WeightedTokens' END;
        DECLARE @Desc bit = CASE WHEN @SortBy IN (N'AccountName', N'Requests', N'Cost', N'WeightedTokens') THEN @SortDescending ELSE 1 END;

        SELECT g.AccountId, g.TenantType, g.AccountName, g.Requests, g.WeightedTokens, g.InputTokens, g.OutputTokens, g.Cost, g.UnpricedRequests
        FROM @Agg AS g
        ORDER BY CASE WHEN @Col = N'AccountName' AND @Desc = 1 THEN g.AccountName END DESC,
                 CASE WHEN @Col = N'AccountName' AND @Desc = 0 THEN g.AccountName END ASC,
                 CASE WHEN @Col = N'Requests' AND @Desc = 1 THEN g.Requests END DESC,
                 CASE WHEN @Col = N'Requests' AND @Desc = 0 THEN g.Requests END ASC,
                 CASE WHEN @Col = N'Cost' AND @Desc = 1 THEN g.Cost END DESC,
                 CASE WHEN @Col = N'Cost' AND @Desc = 0 THEN g.Cost END ASC,
                 CASE WHEN @Col = N'WeightedTokens' AND @Desc = 1 THEN g.WeightedTokens END DESC,
                 CASE WHEN @Col = N'WeightedTokens' AND @Desc = 0 THEN g.WeightedTokens END ASC,
                 g.AccountId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Agg;

        SELECT ISNULL(SUM(g.Requests), 0) AS Requests, ISNULL(SUM(g.WeightedTokens), 0) AS WeightedTokens, ISNULL(SUM(g.InputTokens), 0) AS InputTokens,
               ISNULL(SUM(g.OutputTokens), 0) AS OutputTokens, SUM(g.Cost) AS Cost, ISNULL(SUM(g.UnpricedRequests), 0) AS UnpricedRequests
        FROM @Agg AS g;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AssistantRequest_CreatedAt' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest'))
    CREATE INDEX IX_AssistantRequest_CreatedAt ON AIAssistant.AssistantRequest (CreatedAt) INCLUDE (AccountId, WeightedTokens, InputTokens, OutputTokens, Cost);
GO

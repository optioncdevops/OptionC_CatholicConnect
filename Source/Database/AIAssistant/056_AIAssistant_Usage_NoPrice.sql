-- AIAssistant, step 56: NO MODEL PRICES (owner decision 2026-12-09: "I don't want the model pricing"). Safe to run more than once. Depends on 006, 022, 024, 036, 041, 052.
-- Scripts 036 and 052 created the current text of AIAssistant.usp_Usage_Manage and AIAssistant.usp_Model_Manage; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
-- NOTHING in the chat, the usage or the access path needs a price row any more. The table AIAssistant.ModelPrice, its procedure AIAssistant.usp_ModelPrice_Manage (script 023) and the column AssistantRequest.Cost STAY in the database
-- untouched (old rows, no data loss); the API no longer calls usp_ModelPrice_Manage and no code reads a price. TOKEN WEIGHTS (script 024, usp_TokenWeight_Manage) stay: they decide how many limit tokens one real token costs and
-- do not need a price.
-- usp_Usage_Manage @ActionId, in ascending order with no gaps: 1 = record one model call (One: CHANGED: the weighted tokens come from AIAssistant.TokenWeight as before; NO price is read and AssistantRequest.Cost is stored NULL; the key's
--   token limit is debited through usp_TokenBudget_Manage ActionId 6 in the same transaction; the first result row is RequestId and WeightedTokens (the Cost column is gone), the second the debited budgets), 2 = RESERVED (Two), 3 = RESERVED
--   (Three), 4 = get one request (Four: the Cost column is gone), 5 = usage list (Five: CHANGED: the Cost column is gone; everything else, Source and SavedTokens included, unchanged), 6 = usage summary per account and its totals (Six:
--   CHANGED: Cost and UnpricedRequests are gone from the account rows and from the totals row; Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens, CacheReadTokens, CacheWriteTokens and CacheHitRatio are
--   unchanged; a sort by Cost is no longer a sort column and falls back to the default order, weighted tokens highest first).
-- usp_Model_Manage @ActionId (script 052 unchanged except 5): 1 add a model, 2 update a model, 3 and 4 RESERVED, 5 = list the models of @ProviderId, every provider when NULL (CHANGED: the HasPrice column is gone; no price table is read),
--   6 = the picker of active models (unchanged).
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId, IX_AssistantRequest_CreatedAt, IX_Model_ProviderId, UX_Model_Provider_ModelCode.
SET NOCOUNT ON;
SET XACT_ABORT ON;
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

            INSERT INTO AIAssistant.AssistantRequest (ConversationId, AccountId, UserId, CredentialId, KeySource, IsBillable, ProviderId, ModelId, InputTokens, OutputTokens,
                                                      CacheReadTokens, CacheWriteTokens, WeightedTokens, LatencyMs, Outcome, ErrorCode, IsEstimated)
            VALUES (@ConversationId, @AccountId, @UserId, @CredentialId, @KeySource, CASE WHEN @KeySource = 1 THEN 1 ELSE 0 END, @ProviderId, @ModelId, @In, @Out, @CacheRead, @CacheWrite,
                    @Weighted, @LatencyMs, @Outcome, @ErrorCode, ISNULL(@IsEstimated, 0));
            DECLARE @NewId bigint = CAST(SCOPE_IDENTITY() AS bigint);

            DECLARE @Debited TABLE (BudgetId int NOT NULL, ScopeType tinyint NOT NULL, BalanceTokens bigint NOT NULL, PeriodGrantedTokens bigint NOT NULL, WarnAtPercent tinyint NOT NULL);
            IF @Weighted > 0 AND @CredentialId IS NOT NULL
                INSERT INTO @Debited (BudgetId, ScopeType, BalanceTokens, PeriodGrantedTokens, WarnAtPercent)
                EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 6, @DioceseId = @DioceseId, @ParishId = @ParishId, @CredentialId = @CredentialId, @KeySource = @KeySource,
                                                        @WeightedTokens = @Weighted, @RequestId = @NewId;
            COMMIT TRANSACTION;

            SELECT @NewId AS RequestId, @Weighted AS WeightedTokens;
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
               r.CacheWriteTokens, r.WeightedTokens, r.LatencyMs, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt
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
               pr.Name AS ProviderName, m.ModelCode, r.InputTokens, r.OutputTokens, r.CacheReadTokens, r.CacheWriteTokens, r.WeightedTokens, r.Outcome, r.ErrorCode, r.IsEstimated, r.CreatedAt, r.Source, r.SavedTokens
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
                            InputTokens bigint NOT NULL, OutputTokens bigint NOT NULL,
                            FaqAnswerCount bigint NOT NULL, SavedTokens bigint NOT NULL, CacheReadTokens bigint NOT NULL, CacheWriteTokens bigint NOT NULL);

        INSERT INTO @Agg (AccountId, TenantType, AccountName, Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens, CacheReadTokens, CacheWriteTokens)
        SELECT t.AccountId, a.TenantType, ISNULL(ap.Name, ad.Name), t.Requests, t.WeightedTokens, t.InputTokens, t.OutputTokens, t.FaqAnswerCount, t.SavedTokens, t.CacheReadTokens, t.CacheWriteTokens
        FROM (SELECT r.AccountId, COUNT_BIG(1) AS Requests, SUM(r.WeightedTokens) AS WeightedTokens, SUM(r.InputTokens) AS InputTokens, SUM(r.OutputTokens) AS OutputTokens,
                     SUM(CASE WHEN r.Source = 2 THEN CAST(1 AS bigint) ELSE CAST(0 AS bigint) END) AS FaqAnswerCount, SUM(r.SavedTokens) AS SavedTokens,
                     SUM(r.CacheReadTokens) AS CacheReadTokens, SUM(r.CacheWriteTokens) AS CacheWriteTokens
              FROM AIAssistant.AssistantRequest AS r
              WHERE (@DateFrom IS NULL OR r.CreatedAt >= @DateFrom) AND (@DateTo IS NULL OR r.CreatedAt < @DateTo)
              GROUP BY r.AccountId) AS t
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = t.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE @Search IS NULL OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%';

        -- an unknown or missing sort column (the retired Cost included) falls back to the default order: weighted tokens, highest first
        DECLARE @Col nvarchar(50) = CASE WHEN @SortBy IN (N'AccountName', N'Requests', N'WeightedTokens') THEN @SortBy ELSE N'WeightedTokens' END;
        DECLARE @Desc bit = CASE WHEN @SortBy IN (N'AccountName', N'Requests', N'WeightedTokens') THEN @SortDescending ELSE 1 END;

        SELECT g.AccountId, g.TenantType, g.AccountName, g.Requests, g.WeightedTokens, g.InputTokens, g.OutputTokens,
               g.FaqAnswerCount, g.SavedTokens, g.CacheReadTokens, g.CacheWriteTokens,
               CAST(CAST(g.CacheReadTokens AS decimal(28, 6)) / NULLIF(g.InputTokens + g.CacheReadTokens + g.CacheWriteTokens, 0) AS decimal(9, 4)) AS CacheHitRatio
        FROM @Agg AS g
        ORDER BY CASE WHEN @Col = N'AccountName' AND @Desc = 1 THEN g.AccountName END DESC,
                 CASE WHEN @Col = N'AccountName' AND @Desc = 0 THEN g.AccountName END ASC,
                 CASE WHEN @Col = N'Requests' AND @Desc = 1 THEN g.Requests END DESC,
                 CASE WHEN @Col = N'Requests' AND @Desc = 0 THEN g.Requests END ASC,
                 CASE WHEN @Col = N'WeightedTokens' AND @Desc = 1 THEN g.WeightedTokens END DESC,
                 CASE WHEN @Col = N'WeightedTokens' AND @Desc = 0 THEN g.WeightedTokens END ASC,
                 g.AccountId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Agg;

        SELECT t.Requests, t.WeightedTokens, t.InputTokens, t.OutputTokens, t.FaqAnswerCount, t.SavedTokens, t.CacheReadTokens, t.CacheWriteTokens,
               CAST(CAST(t.CacheReadTokens AS decimal(28, 6)) / NULLIF(t.InputTokens + t.CacheReadTokens + t.CacheWriteTokens, 0) AS decimal(9, 4)) AS CacheHitRatio
        FROM (SELECT ISNULL(SUM(g.Requests), 0) AS Requests, ISNULL(SUM(g.WeightedTokens), 0) AS WeightedTokens, ISNULL(SUM(g.InputTokens), 0) AS InputTokens,
                     ISNULL(SUM(g.OutputTokens), 0) AS OutputTokens, ISNULL(SUM(g.FaqAnswerCount), 0) AS FaqAnswerCount,
                     ISNULL(SUM(g.SavedTokens), 0) AS SavedTokens, ISNULL(SUM(g.CacheReadTokens), 0) AS CacheReadTokens, ISNULL(SUM(g.CacheWriteTokens), 0) AS CacheWriteTokens
              FROM @Agg AS g) AS t;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Model_Manage
    @ActionId          int,
    @Id                int           = NULL,
    @ProviderId        int           = NULL,
    @ModelCode         nvarchar(100) = NULL,
    @DisplayName       nvarchar(100) = NULL,
    @SupportsTools     bit           = NULL,
    @SupportsStreaming bit           = NULL,
    @SupportsCaching   bit           = NULL,
    @SupportsThinking  bit           = NULL,
    @ContextWindow     int           = NULL,
    @MaxOutputTokens   int           = NULL,
    @IsActive          bit           = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @SizeTier          tinyint       = NULL,
    @AccountId         int           = NULL,
    @ProviderIds       nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int, @After nvarchar(max);

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.Model WITH (UPDLOCK, HOLDLOCK) WHERE ProviderId = @ProviderId AND ModelCode = @ModelCode)
                SET @NewId = -2;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SupportsTools, SupportsStreaming, SupportsCaching, SupportsThinking, ContextWindow, MaxOutputTokens, SizeTier, IsActive, CreatedBy)
                VALUES (@ProviderId, @ModelCode, @DisplayName, ISNULL(@SupportsTools, 0), ISNULL(@SupportsStreaming, 0), ISNULL(@SupportsCaching, 0), ISNULL(@SupportsThinking, 0),
                        @ContextWindow, @MaxOutputTokens, @SizeTier, ISNULL(@IsActive, 1), @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.SizeTier, m.IsActive
                                 FROM AIAssistant.Model AS m WHERE m.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Model', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @NewId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update a model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Before nvarchar(max), @Rows int;
            SELECT @Before = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.SizeTier, m.IsActive
                              FROM AIAssistant.Model AS m WHERE m.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.Model
            SET DisplayName = @DisplayName, SupportsTools = ISNULL(@SupportsTools, SupportsTools), SupportsStreaming = ISNULL(@SupportsStreaming, SupportsStreaming),
                SupportsCaching = ISNULL(@SupportsCaching, SupportsCaching), SupportsThinking = ISNULL(@SupportsThinking, SupportsThinking),
                ContextWindow = @ContextWindow, MaxOutputTokens = @MaxOutputTokens, SizeTier = @SizeTier, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SET @Rows = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.SizeTier, m.IsActive
                                 FROM AIAssistant.Model AS m WHERE m.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Model', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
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
        THROW 50003, 'A model is deactivated and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- reserved
        THROW 50003, 'The model list carries every column of a model; ActionId 4 is reserved.', 1;
    ELSE IF @ActionId = 5   -- list the models of a provider (the whole list)
    BEGIN
        SELECT m.Id, m.ProviderId, p.Name AS ProviderName, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow,
               m.MaxOutputTokens, m.ToolChatStatus, m.IsActive,
               m.UpdatedAt, m.SizeTier
        FROM AIAssistant.Model AS m
        INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId
        WHERE @ProviderId IS NULL OR m.ProviderId = @ProviderId
        ORDER BY m.IsActive DESC, m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 6   -- the active models staff can pick (a provider, several providers, the providers of an account, or all)
    BEGIN
        DECLARE @PickProviders TABLE (ProviderId int NOT NULL PRIMARY KEY);
        IF LTRIM(RTRIM(@ProviderIds)) = N'' SET @ProviderIds = NULL;
        IF @ProviderId IS NULL AND @ProviderIds IS NOT NULL
            INSERT INTO @PickProviders (ProviderId)
            SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) FROM STRING_SPLIT(@ProviderIds, N',') AS s WHERE TRY_CAST(LTRIM(RTRIM(s.value)) AS int) IS NOT NULL;
        IF @ProviderId IS NULL AND NOT EXISTS (SELECT 1 FROM @PickProviders) AND @AccountId IS NOT NULL
            INSERT INTO @PickProviders (ProviderId) SELECT DISTINCT u.ProviderId FROM AIAssistant.fn_AccountKey_Usable(@AccountId) AS u;

        SELECT m.Id, m.DisplayName, m.ModelCode, m.SizeTier, m.ProviderId
        FROM AIAssistant.Model AS m
        WHERE m.IsActive = 1
          AND (@ProviderId IS NOT NULL AND m.ProviderId = @ProviderId
               OR @ProviderId IS NULL AND EXISTS (SELECT 1 FROM @PickProviders AS pp WHERE pp.ProviderId = m.ProviderId)
               OR @ProviderId IS NULL AND @AccountId IS NULL AND @ProviderIds IS NULL)
        ORDER BY ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

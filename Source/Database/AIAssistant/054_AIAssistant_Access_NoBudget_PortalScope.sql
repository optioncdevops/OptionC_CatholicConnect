-- AIAssistant service, step 54: NO TOKEN BUDGET PRODUCT, A KEY WITH NO LIMIT NEVER BLOCKS, THE PORTAL DECIDES THE ACCOUNT (owner decisions 2026-12-09). Safe to run more than once. Depends on 005, 010, 011, 026, 044, 047, 048, 049, 053.
-- Scripts 010, 026 and 049 created these procedures; this script re-creates them (CREATE OR ALTER) so no applied script is edited. Every column of both result sets of the access check, the user and language checks, the
-- model and key resolution and the one-round-trip shape are unchanged. What changes:
--   1. ReasonCode 7 (NoBudget) is RETIRED and never returned again (the number is never reused): a key, own or platform, with no ACTIVE token limit has NO limit and never blocks. The old refusal "a platform key with no budget" is gone.
--   2. Only ScopeType 1 budgets (the token limit of the KEY that serves the resolved model, script 053) count in the access check (@Budget, ReasonCode 6 LimitReached = a limit with HardStop whose balance is under
--      MinReserveTokens; IsWarning = the used percent reached WarnAtPercent) and in usp_TokenBudget_Manage ActionId 6 (the usage debit). Budgets of ScopeType 2 (parish) and 3 (diocese) that exist from earlier work are IGNORED:
--      nobody creates them any more, the Acutis screen no longer shows them, and they no longer block or debit. The rows stay (history). ActionIds 1, 2, 4, 5 and 7 of usp_TokenBudget_Manage are unchanged (7 still refreshes every due budget).
--   3. PORTAL AND ACCOUNT (usp_Access_Resolve only; the arguments come from the verified token, never from the request): ISNULL(@ParishId, 0) > 0 = the PARISH portal: the account is the TenantType 2 account of that parish ONLY,
--      with NO fallback to the diocese account; otherwise the DIOCESE portal: the account is the TenantType 1 account of @DioceseId with no parish ONLY. TenantAiAccount.ApplyToChildParishes is never read (the owner does not want
--      the option; existing rows are ignored). A user with no account of his own portal gets ReasonCode 1.
-- usp_Access_Resolve (@DioceseId, @ParishId, @UserId, @RequestedModelId) ReasonCode: 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 RETIRED (never returned), 8 NoModel. usp_Access_ResolveAccount(@AccountId)
-- is the same chain for one account with no user check (a staff test message; reason 3 never happens).
-- usp_TokenBudget_Manage @ActionId, in ascending order with no gaps (unchanged except 6): 1 save a budget (One), 2 ledger entry (Two), 3 RESERVED (Three), 4 get by scope (Four), 5 ledger page (Five), 6 record usage (Six: CHANGED, the key's
-- budget only), 7 refresh due budgets (Seven).
-- Indexes used: UX_TokenBudget_Scope, IX_ApiCredential_AccountId, PK_TenantAiAccountKey, PK_ApiCredential, PK_Provider, IX_Model_ProviderId, PK_ApiCredentialModel, PK_TenantAiAccountModel, UX_TenantAiAccount_Parish, UX_TenantAiAccount_Diocese.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
CREATE OR ALTER PROCEDURE AIAssistant.usp_TokenBudget_Manage
    @ActionId         int,
    @BudgetId         int           = NULL,
    @ScopeType        tinyint       = NULL,
    @ScopeId          int           = NULL,
    @CountsKeySource  tinyint       = NULL,
    @PeriodType       tinyint       = NULL,
    @MonthlyAllowance bigint        = NULL,
    @WarnAtPercent    tinyint       = NULL,
    @HardStop         bit           = NULL,
    @IsActive         bit           = NULL,
    @ExpiresOn        datetime2     = NULL,
    @EntryType        tinyint       = NULL,
    @Tokens           bigint        = NULL,
    @Reference        nvarchar(200) = NULL,
    @Reason           nvarchar(500) = NULL,
    @DioceseId        int           = NULL,
    @ParishId         int           = NULL,
    @CredentialId     int           = NULL,
    @KeySource        tinyint       = NULL,
    @WeightedTokens   bigint        = NULL,
    @RequestId        bigint        = NULL,
    @CreatedBy        int           = NULL,
    @UpdatedBy        int           = NULL,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @NextMonth datetime2 = DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(@Now), MONTH(@Now), 1));

    IF @ActionId = 1        -- save a budget
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- the scope must exist
            IF NOT ((@ScopeType = 1 AND EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Id = @ScopeId))
                 OR (@ScopeType = 2 AND EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ScopeId))
                 OR (@ScopeType = 3 AND EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @ScopeId)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT CAST(NULL AS int) AS Id;
                RETURN;
            END;

            DECLARE @Id int = (SELECT Id FROM AIAssistant.TokenBudget WHERE ScopeType = @ScopeType AND ScopeId = @ScopeId);
            DECLARE @Before nvarchar(max), @After nvarchar(max), @Action nvarchar(20);

            IF @Id IS NULL
            BEGIN
                INSERT INTO AIAssistant.TokenBudget (ScopeType, ScopeId, CountsKeySource, PeriodType, MonthlyAllowance, WarnAtPercent, HardStop, IsActive, ExpiresOn, NextResetOn, CreatedBy)
                VALUES (@ScopeType, @ScopeId, ISNULL(@CountsKeySource, 1), ISNULL(@PeriodType, 1), CASE WHEN @PeriodType = 2 THEN @MonthlyAllowance END, ISNULL(@WarnAtPercent, 80),
                        ISNULL(@HardStop, 1), ISNULL(@IsActive, 1), @ExpiresOn, CASE WHEN @PeriodType = 2 THEN @NextMonth END, @CreatedBy);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
                SET @Action = N'Insert';

                IF @PeriodType = 2
                BEGIN
                    UPDATE AIAssistant.TokenBudget SET BalanceTokens = @MonthlyAllowance, PeriodGrantedTokens = @MonthlyAllowance WHERE Id = @Id;
                    INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason, CreatedBy)
                    VALUES (@Id, 5, @MonthlyAllowance, @MonthlyAllowance, N'First monthly allowance.', @CreatedBy);
                END;
            END
            ELSE
            BEGIN
                SELECT @Before = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                UPDATE AIAssistant.TokenBudget
                SET CountsKeySource  = ISNULL(@CountsKeySource, CountsKeySource),
                    PeriodType       = ISNULL(@PeriodType, PeriodType),
                    MonthlyAllowance = CASE WHEN ISNULL(@PeriodType, PeriodType) = 2 THEN ISNULL(@MonthlyAllowance, MonthlyAllowance) END,
                    NextResetOn      = CASE WHEN ISNULL(@PeriodType, PeriodType) = 2 THEN ISNULL(NextResetOn, @NextMonth) END,
                    WarnAtPercent    = ISNULL(@WarnAtPercent, WarnAtPercent),
                    HardStop         = ISNULL(@HardStop, HardStop),
                    IsActive         = ISNULL(@IsActive, IsActive),
                    ExpiresOn        = @ExpiresOn,
                    UpdatedBy        = @UpdatedBy,
                    UpdatedAt        = @Now
                WHERE Id = @Id;
                SET @Action = N'Update';
            END;

            SELECT @After = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TokenBudget', CAST(@Id AS nvarchar(50)), @Action, @Before, @After, ISNULL(@UpdatedBy, @CreatedBy));
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;

            COMMIT TRANSACTION;
            SELECT @Id AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- add a ledger entry (grant, adjustment, refund)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewBalance bigint, @LedgerId bigint;

            UPDATE AIAssistant.TokenBudget
            SET @NewBalance = BalanceTokens = BalanceTokens + @Tokens,
                PeriodGrantedTokens = PeriodGrantedTokens + CASE WHEN @EntryType = 1 AND @Tokens > 0 THEN @Tokens ELSE 0 END,
                UpdatedBy = @CreatedBy, UpdatedAt = @Now
            WHERE Id = @BudgetId;

            IF @@ROWCOUNT = 1
            BEGIN
                INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reference, Reason, CreatedBy)
                VALUES (@BudgetId, @EntryType, @Tokens, @NewBalance, @Reference, @Reason, @CreatedBy);
                SET @LedgerId = CAST(SCOPE_IDENTITY() AS bigint);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'TokenLedger', CAST(@LedgerId AS nvarchar(50)), N'Insert', NULL,
                        (SELECT @BudgetId AS BudgetId, @EntryType AS EntryType, @Tokens AS Tokens, @NewBalance AS BalanceAfter, @Reference AS Reference FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @CreatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @LedgerId AS LedgerId, @NewBalance AS BalanceTokens;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved: the ledger is append only
        THROW 50003, 'The ledger is append only; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get a budget by scope
        SELECT b.Id, b.ScopeType, b.ScopeId, b.CountsKeySource, b.PeriodType, b.MonthlyAllowance, b.WarnAtPercent, b.HardStop, b.IsActive, b.BalanceTokens,
               b.PeriodGrantedTokens, b.ExpiresOn, b.NextResetOn,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent
        FROM AIAssistant.TokenBudget AS b
        WHERE b.ScopeType = @ScopeType AND b.ScopeId = @ScopeId;
    ELSE IF @ActionId = 5   -- ledger of one budget: one page, then the total count
    BEGIN
        SELECT l.Id, l.EntryType, l.Tokens, l.BalanceAfter, l.Reference, l.Reason, l.RequestId, l.CreatedBy, l.CreatedAt
        FROM AIAssistant.TokenLedger AS l
        WHERE l.BudgetId = @BudgetId
        ORDER BY CASE WHEN @SortBy = N'Tokens' AND @SortDescending = 1 THEN l.Tokens END DESC,
                 CASE WHEN @SortBy = N'Tokens' AND @SortDescending = 0 THEN l.Tokens END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN l.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'CreatedAt') = N'CreatedAt' AND @SortDescending = 1 THEN l.CreatedAt END DESC,
                 l.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.TokenLedger WHERE BudgetId = @BudgetId;
    END
    ELSE IF @ActionId = 6   -- record the usage of one model call
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Debited TABLE (BudgetId int NOT NULL, BalanceTokens bigint NOT NULL);

            UPDATE b SET BalanceTokens = b.BalanceTokens - @WeightedTokens, UpdatedAt = @Now
            OUTPUT inserted.Id, inserted.BalanceTokens INTO @Debited (BudgetId, BalanceTokens)
            FROM AIAssistant.TokenBudget AS b
            WHERE b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = @CredentialId;   -- ONLY the token limit of the key that served the call is debited (script 054); parish and diocese budgets are ignored

            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, RequestId)
            SELECT BudgetId, 2, -@WeightedTokens, BalanceTokens, @RequestId FROM @Debited;
            COMMIT TRANSACTION;

            SELECT d.BudgetId, b.ScopeType, d.BalanceTokens, b.PeriodGrantedTokens, b.WarnAtPercent
            FROM @Debited AS d INNER JOIN AIAssistant.TokenBudget AS b ON b.Id = d.BudgetId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- refresh the budgets that are due
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Monthly TABLE (BudgetId int NOT NULL, OldBalance bigint NOT NULL, NewBalance bigint NOT NULL, Allowance bigint NOT NULL);
            DECLARE @Expired TABLE (BudgetId int NOT NULL, OldBalance bigint NOT NULL);

            UPDATE b SET BalanceTokens = CASE WHEN b.BalanceTokens < 0 THEN b.BalanceTokens ELSE 0 END + b.MonthlyAllowance,
                         PeriodGrantedTokens = b.MonthlyAllowance, NextResetOn = @NextMonth, UpdatedAt = @Now
            OUTPUT inserted.Id, deleted.BalanceTokens, inserted.BalanceTokens, inserted.MonthlyAllowance INTO @Monthly (BudgetId, OldBalance, NewBalance, Allowance)
            FROM AIAssistant.TokenBudget AS b
            WHERE b.IsActive = 1 AND b.PeriodType = 2 AND b.NextResetOn <= @Now;

            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason)
            SELECT BudgetId, 4, -OldBalance, 0, N'Monthly allowance expired.' FROM @Monthly WHERE OldBalance > 0;
            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason)
            SELECT BudgetId, 5, Allowance, NewBalance, N'Monthly allowance.' FROM @Monthly;

            UPDATE b SET BalanceTokens = 0, UpdatedAt = @Now
            OUTPUT inserted.Id, deleted.BalanceTokens INTO @Expired (BudgetId, OldBalance)
            FROM AIAssistant.TokenBudget AS b
            WHERE b.IsActive = 1 AND b.PeriodType = 1 AND b.ExpiresOn <= @Now AND b.BalanceTokens > 0;
            INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason)
            SELECT BudgetId, 4, -OldBalance, 0, N'Prepaid tokens expired.' FROM @Expired;

            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @Monthly) + (SELECT COUNT(1) FROM @Expired) AS RowsAffected;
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

CREATE OR ALTER PROCEDURE AIAssistant.usp_Access_Resolve
    @DioceseId int,
    @ParishId  int = NULL,
    @UserId    int,
    @RequestedModelId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @MinReserve bigint = ISNULL((SELECT TRY_CAST(SettingValue AS bigint) FROM AIAssistant.Setting WHERE SettingKey = N'MinReserveTokens'), 2000);

    IF EXISTS (SELECT 1 FROM AIAssistant.TokenBudget
               WHERE IsActive = 1 AND ((PeriodType = 2 AND NextResetOn <= @Now) OR (PeriodType = 1 AND ExpiresOn <= @Now AND BalanceTokens > 0)))
    BEGIN
        DECLARE @Ignore TABLE (RowsAffected int);
        INSERT INTO @Ignore EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 7;
    END;

    DECLARE @Reason int = 0, @AccountId int;

    -- THE PORTAL DECIDES THE ACCOUNT, and the portal comes only from the verified token: a parish user (a parish id above 0) is served ONLY by the account of his own parish (TenantType 2), a diocese user ONLY by the
    -- account of his diocese (TenantType 1, no parish). There is no fallback from a parish to the diocese account, and ApplyToChildParishes is never read.
    IF ISNULL(@ParishId, 0) > 0
        SELECT TOP (1) @AccountId = Id FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = @ParishId;
    ELSE
        SELECT TOP (1) @AccountId = Id FROM AIAssistant.TenantAiAccount WHERE TenantType = 1 AND DioceseId = @DioceseId AND ParishId IS NULL;

    DECLARE @TenantType tinyint, @AccDioceseId int, @AccParishId int, @IsEnabled bit, @AllowAll bit,
            @DefaultLanguage nvarchar(10), @AssistantName nvarchar(100), @Greeting nvarchar(500), @Tone nvarchar(50), @SupportEn nvarchar(500), @SupportEs nvarchar(500);
    DECLARE @UserLanguage nvarchar(10), @CredentialId int, @Source tinyint, @ProviderId int, @ProviderCode nvarchar(50), @ProviderKind tinyint, @BaseUrl nvarchar(500);
    DECLARE @ModelId int, @ModelCode nvarchar(100), @IsWarning bit = 0;
    DECLARE @AllowedModelCount int = 0, @RequestedModelAllowed bit = 1, @ModelDisplayName nvarchar(100), @ModelSizeTier tinyint;
    DECLARE @Allowed TABLE (ModelId int NOT NULL PRIMARY KEY, ModelCode nvarchar(100) NOT NULL, DisplayName nvarchar(100) NOT NULL, SizeTier tinyint NULL, IsDefault bit NOT NULL, CredentialId int NOT NULL, KeySource tinyint NOT NULL,
                            ProviderId int NOT NULL, ProviderCode nvarchar(50) NOT NULL, ProviderKind tinyint NOT NULL, BaseUrl nvarchar(500) NULL);

    IF @AccountId IS NULL
        SET @Reason = 1;
    ELSE
    BEGIN
        SELECT @TenantType = TenantType, @AccDioceseId = DioceseId, @AccParishId = ParishId, @IsEnabled = IsEnabled, @AllowAll = AllowAllUsers, @DefaultLanguage = DefaultLanguage,
               @AssistantName = AssistantName, @Greeting = Greeting, @Tone = Tone, @SupportEn = SupportContactTextEn, @SupportEs = SupportContactTextEs
        FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId;

        IF @IsEnabled = 0
            SET @Reason = 2;

        IF @Reason = 0
        BEGIN
            DECLARE @UserOk bit = 0;
            SELECT @UserOk = 1 FROM dbo.UserDetails AS u
            WHERE u.Id = @UserId AND u.IsActive = 1 AND u.IsDeleted = 0
              AND (@AllowAll = 1 OR EXISTS (SELECT 1 FROM AIAssistant.TenantAiUserAccess AS x WHERE x.AccountId = @AccountId AND x.UserId = u.Id AND x.IsAllowed = 1));
            IF @UserOk = 0 SET @Reason = 3;
            SELECT @UserLanguage = Language FROM AIAssistant.TenantAiUserAccess WHERE AccountId = @AccountId AND UserId = @UserId;
        END;

        IF @Reason = 0
        BEGIN
            -- the models the account may use across ALL its usable keys, with the key used for each model (AIAssistant.fn_AccountModel_AllowedAll, script 048); a requested model that is in the set is the
            -- one used (and its key), otherwise the account default (and its key)
            INSERT INTO @Allowed (ModelId, ModelCode, DisplayName, SizeTier, IsDefault, CredentialId, KeySource, ProviderId, ProviderCode, ProviderKind, BaseUrl)
            SELECT a.ModelId, a.ModelCode, a.DisplayName, a.SizeTier, a.IsDefault, a.CredentialId, a.KeySource, a.ProviderId, a.ProviderCode, a.ProviderKind, a.BaseUrl
            FROM AIAssistant.fn_AccountModel_AllowedAll(@AccountId) AS a;
            SELECT @AllowedModelCount = COUNT(1) FROM @Allowed;

            IF @AllowedModelCount = 0
            BEGIN
                -- no model: 8 NoModel when the account has usable keys; otherwise 5 KeyInvalid when it has keys that are not usable (invalid, expired, a disabled platform key, an inactive provider), else 4 NoKey
                IF EXISTS (SELECT 1 FROM AIAssistant.fn_AccountKey_Usable(@AccountId))
                    SET @Reason = 8;
                ELSE IF EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE AccountId = @AccountId AND Source = 2 AND Status IN (1, 2))
                     OR EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey WHERE AccountId = @AccountId AND IsActive = 1)
                    SET @Reason = 5;
                ELSE
                    SET @Reason = 4;
            END
            ELSE
            BEGIN
                IF @RequestedModelId IS NOT NULL
                    SET @RequestedModelAllowed = CASE WHEN EXISTS (SELECT 1 FROM @Allowed WHERE ModelId = @RequestedModelId) THEN 1 ELSE 0 END;
                SELECT TOP (1) @ModelId = a.ModelId, @ModelCode = a.ModelCode, @ModelDisplayName = a.DisplayName, @ModelSizeTier = a.SizeTier, @CredentialId = a.CredentialId, @Source = a.KeySource,
                               @ProviderId = a.ProviderId, @ProviderCode = a.ProviderCode, @ProviderKind = a.ProviderKind, @BaseUrl = a.BaseUrl
                FROM @Allowed AS a
                ORDER BY CASE WHEN a.ModelId = @RequestedModelId THEN 0 ELSE 1 END, CASE WHEN a.IsDefault = 1 THEN 0 ELSE 1 END, a.ModelId;
            END;
        END;
    END;

    DECLARE @Budget TABLE (BudgetId int NOT NULL PRIMARY KEY, ScopeType tinyint NOT NULL, ScopeId int NOT NULL, BalanceTokens bigint NOT NULL, PeriodGrantedTokens bigint NOT NULL,
                           WarnAtPercent tinyint NOT NULL, HardStop bit NOT NULL, UsedPercent decimal(9, 2) NULL);
    IF @Reason = 0
    BEGIN

        INSERT INTO @Budget (BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent)
        SELECT b.Id, b.ScopeType, b.ScopeId, b.BalanceTokens, b.PeriodGrantedTokens, b.WarnAtPercent, b.HardStop,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END
        FROM AIAssistant.TokenBudget AS b
        WHERE b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = @CredentialId;   -- ONLY the token limit of the key that serves the model counts: no limit = no row = never blocked

        IF EXISTS (SELECT 1 FROM @Budget WHERE HardStop = 1 AND BalanceTokens < @MinReserve) SET @Reason = 6;
        ELSE IF EXISTS (SELECT 1 FROM @Budget WHERE UsedPercent IS NOT NULL AND UsedPercent >= WarnAtPercent) SET @IsWarning = 1;
    END;

    SELECT @Reason AS ReasonCode, @AccountId AS AccountId, @TenantType AS TenantType, @AccDioceseId AS AccountDioceseId, @AccParishId AS AccountParishId,
           @UserLanguage AS UserLanguage, @DefaultLanguage AS DefaultLanguage, @AssistantName AS AssistantName, @Greeting AS Greeting, @Tone AS Tone,
           @SupportEn AS SupportContactTextEn, @SupportEs AS SupportContactTextEs,
           @CredentialId AS CredentialId, @Source AS KeySource, @ProviderId AS ProviderId, @ProviderCode AS ProviderCode, @ProviderKind AS ProviderKind, @BaseUrl AS BaseUrl,
           @ModelId AS ModelId, @ModelCode AS ModelCode, @IsWarning AS IsWarning, (SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1) AS ConfigVersion,
           @AllowedModelCount AS AllowedModelCount, @RequestedModelAllowed AS RequestedModelAllowed, @ModelDisplayName AS ModelDisplayName, @ModelSizeTier AS ModelSizeTier;

    SELECT BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent FROM @Budget ORDER BY ScopeType, BudgetId;
END
GO

-- ---- usp_Access_ResolveAccount ----
CREATE OR ALTER PROCEDURE AIAssistant.usp_Access_ResolveAccount
    @AccountId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @MinReserve bigint = ISNULL((SELECT TRY_CAST(SettingValue AS bigint) FROM AIAssistant.Setting WHERE SettingKey = N'MinReserveTokens'), 2000);

    IF EXISTS (SELECT 1 FROM AIAssistant.TokenBudget
               WHERE IsActive = 1 AND ((PeriodType = 2 AND NextResetOn <= @Now) OR (PeriodType = 1 AND ExpiresOn <= @Now AND BalanceTokens > 0)))
    BEGIN
        DECLARE @Ignore TABLE (RowsAffected int);
        INSERT INTO @Ignore EXEC AIAssistant.usp_TokenBudget_Manage @ActionId = 7;
    END;

    DECLARE @Reason int = 0, @FoundAccountId int;
    SELECT @FoundAccountId = Id FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId;

    DECLARE @TenantType tinyint, @AccDioceseId int, @AccParishId int, @IsEnabled bit,
            @DefaultLanguage nvarchar(10), @AssistantName nvarchar(100), @Greeting nvarchar(500), @Tone nvarchar(50), @SupportEn nvarchar(500), @SupportEs nvarchar(500);
    DECLARE @CredentialId int, @Source tinyint, @ProviderId int, @ProviderCode nvarchar(50), @ProviderKind tinyint, @BaseUrl nvarchar(500);
    DECLARE @ModelId int, @ModelCode nvarchar(100), @IsWarning bit = 0;
    DECLARE @AllowedModelCount int = 0, @RequestedModelAllowed bit = 1, @ModelDisplayName nvarchar(100), @ModelSizeTier tinyint;
    DECLARE @Allowed TABLE (ModelId int NOT NULL PRIMARY KEY, ModelCode nvarchar(100) NOT NULL, DisplayName nvarchar(100) NOT NULL, SizeTier tinyint NULL, IsDefault bit NOT NULL, CredentialId int NOT NULL, KeySource tinyint NOT NULL,
                            ProviderId int NOT NULL, ProviderCode nvarchar(50) NOT NULL, ProviderKind tinyint NOT NULL, BaseUrl nvarchar(500) NULL);
    DECLARE @RequestedModelId int = NULL;   -- the staff test message never asks for a model: the account default is used

    IF @FoundAccountId IS NULL
        SET @Reason = 1;
    ELSE
    BEGIN
        SELECT @TenantType = TenantType, @AccDioceseId = DioceseId, @AccParishId = ParishId, @IsEnabled = IsEnabled, @DefaultLanguage = DefaultLanguage,
               @AssistantName = AssistantName, @Greeting = Greeting, @Tone = Tone, @SupportEn = SupportContactTextEn, @SupportEs = SupportContactTextEs
        FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId;

        IF @IsEnabled = 0
            SET @Reason = 2;

        IF @Reason = 0
        BEGIN
            -- the models the account may use across ALL its usable keys, with the key used for each model (AIAssistant.fn_AccountModel_AllowedAll, script 048); the account default (and its key) is the one used
            INSERT INTO @Allowed (ModelId, ModelCode, DisplayName, SizeTier, IsDefault, CredentialId, KeySource, ProviderId, ProviderCode, ProviderKind, BaseUrl)
            SELECT a.ModelId, a.ModelCode, a.DisplayName, a.SizeTier, a.IsDefault, a.CredentialId, a.KeySource, a.ProviderId, a.ProviderCode, a.ProviderKind, a.BaseUrl
            FROM AIAssistant.fn_AccountModel_AllowedAll(@AccountId) AS a;
            SELECT @AllowedModelCount = COUNT(1) FROM @Allowed;

            IF @AllowedModelCount = 0
            BEGIN
                -- no model: 8 NoModel when the account has usable keys; otherwise 5 KeyInvalid when it has keys that are not usable (invalid, expired, a disabled platform key, an inactive provider), else 4 NoKey
                IF EXISTS (SELECT 1 FROM AIAssistant.fn_AccountKey_Usable(@AccountId))
                    SET @Reason = 8;
                ELSE IF EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE AccountId = @AccountId AND Source = 2 AND Status IN (1, 2))
                     OR EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey WHERE AccountId = @AccountId AND IsActive = 1)
                    SET @Reason = 5;
                ELSE
                    SET @Reason = 4;
            END
            ELSE
            BEGIN
                SELECT TOP (1) @ModelId = a.ModelId, @ModelCode = a.ModelCode, @ModelDisplayName = a.DisplayName, @ModelSizeTier = a.SizeTier, @CredentialId = a.CredentialId, @Source = a.KeySource,
                               @ProviderId = a.ProviderId, @ProviderCode = a.ProviderCode, @ProviderKind = a.ProviderKind, @BaseUrl = a.BaseUrl
                FROM @Allowed AS a
                ORDER BY CASE WHEN a.ModelId = @RequestedModelId THEN 0 ELSE 1 END, CASE WHEN a.IsDefault = 1 THEN 0 ELSE 1 END, a.ModelId;
            END;
        END;
    END;

    DECLARE @Budget TABLE (BudgetId int NOT NULL PRIMARY KEY, ScopeType tinyint NOT NULL, ScopeId int NOT NULL, BalanceTokens bigint NOT NULL, PeriodGrantedTokens bigint NOT NULL,
                           WarnAtPercent tinyint NOT NULL, HardStop bit NOT NULL, UsedPercent decimal(9, 2) NULL);
    IF @Reason = 0
    BEGIN
        INSERT INTO @Budget (BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent)
        SELECT b.Id, b.ScopeType, b.ScopeId, b.BalanceTokens, b.PeriodGrantedTokens, b.WarnAtPercent, b.HardStop,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END
        FROM AIAssistant.TokenBudget AS b
        WHERE b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = @CredentialId;   -- ONLY the token limit of the key that serves the model counts: no limit = no row = never blocked

        IF EXISTS (SELECT 1 FROM @Budget WHERE HardStop = 1 AND BalanceTokens < @MinReserve) SET @Reason = 6;
        ELSE IF EXISTS (SELECT 1 FROM @Budget WHERE UsedPercent IS NOT NULL AND UsedPercent >= WarnAtPercent) SET @IsWarning = 1;
    END;

    SELECT @Reason AS ReasonCode, @FoundAccountId AS AccountId, @TenantType AS TenantType, @AccDioceseId AS AccountDioceseId, @AccParishId AS AccountParishId,
           CAST(NULL AS nvarchar(10)) AS UserLanguage, @DefaultLanguage AS DefaultLanguage, @AssistantName AS AssistantName, @Greeting AS Greeting, @Tone AS Tone,
           @SupportEn AS SupportContactTextEn, @SupportEs AS SupportContactTextEs,
           @CredentialId AS CredentialId, @Source AS KeySource, @ProviderId AS ProviderId, @ProviderCode AS ProviderCode, @ProviderKind AS ProviderKind, @BaseUrl AS BaseUrl,
           @ModelId AS ModelId, @ModelCode AS ModelCode, @IsWarning AS IsWarning, (SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1) AS ConfigVersion,
           @AllowedModelCount AS AllowedModelCount, @RequestedModelAllowed AS RequestedModelAllowed, @ModelDisplayName AS ModelDisplayName, @ModelSizeTier AS ModelSizeTier;

    SELECT BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent FROM @Budget ORDER BY ScopeType, BudgetId;
END
GO

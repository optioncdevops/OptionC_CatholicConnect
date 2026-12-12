-- AIAssistant service, step 53: THE TOKEN LIMIT AND THE MODELS ON THE KEY ITSELF (owner decisions 2026-12-09: "Token Budgets" are gone as a product; a limit is typed on the key form; the models a key was bought for are
-- chosen or typed on the key form; model prices are not wanted). Safe to run more than once. Depends on 004, 005, 006, 009, 015, 020, 022, 041, 046, 050.
-- Scripts 009, 020, 046 and 050 created AIAssistant.usp_ApiCredential_Manage and 015/050 AIAssistant.usp_CustomerKey_Add; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
--
-- THE LIMIT IS THE KEY'S OWN CREDENTIAL-SCOPE BUDGET (AIAssistant.TokenBudget ScopeType 1, ScopeId = the credential id), the existing engine: usage debits it (usp_TokenBudget_Manage 6), the access check refuses a chat when
--   its balance is under MinReserveTokens (ReasonCode 6), the ledger keeps the history. No limit (NULL or 0) = NO budget row that is active = the key is NEVER blocked. Account (parish and diocese) budgets are not created by
--   anyone any more and are ignored by script 054.
--   AIAssistant.usp_ApiCredentialLimit_Apply(@CredentialId, @TokenLimit, @LimitPeriod, @ActorId, @Outcome OUTPUT, @ValidateOnly = 0): no ActionId (single purpose), NO TRANSACTION of its own (the caller wraps it, XACT_ABORT ON).
--     @Outcome 0 ok, -4 the limit is invalid (negative, above 1,000,000,000,000, or a limit with a period that is not 1 Total or 2 Monthly; a limit with no period means 1). @ValidateOnly = 1 checks and writes nothing.
--     No limit: an existing active budget is set IsActive 0 (never deleted, the ledger stays) with an audit row. A limit: NEW budget (Total: PeriodType 1, ledger Grant; Monthly: PeriodType 2, MonthlyAllowance, NextResetOn = the
--     first day of next month UTC, ledger Reset 'First monthly allowance.'; balance = period granted = the limit; WarnAtPercent 80, HardStop 1, CountsKeySource 1); EXISTING ACTIVE budget: what was used in the period
--     (PeriodGrantedTokens - BalanceTokens) is kept, PeriodGrantedTokens = the new limit, BalanceTokens = new limit - used, one ledger row EntryType 3 Adjustment of (new balance - old balance, skipped when 0) 'Token limit changed.',
--     PeriodType/MonthlyAllowance/NextResetOn follow the period (NULL for Total; ExpiresOn NULL); EXISTING INACTIVE budget (the limit was removed before): reactivated fresh, balance = granted = the limit, ledger Adjustment
--     (new balance - old balance) 'Token limit set again.'. Each change writes a ConfigAuditLog row (TableName TokenBudget) and bumps ConfigVersion.
--   AIAssistant.usp_ApiCredentialModel_Apply(@CredentialId, @ProviderId, @ModelIds, @NewModelCode, @NewModelDisplayName, @ReplaceAll, @ActorId, @Outcome OUTPUT, @ValidateOnly = 0): no ActionId, NO TRANSACTION of its own.
--     @Outcome 0 ok, -3 a model is invalid: an id that is not an ACTIVE model of @ProviderId, or a typed code that exists for the provider but is inactive. @ModelIds is a comma list (empty or NULL = none). A typed code
--     (trimmed) that does not exist for the provider is CREATED here as an active AIAssistant.Model (SizeTier 2 Medium, display name = the typed name else the code, no price, never) with a ConfigAuditLog row and a
--     ConfigVersion bump (under UPDLOCK, HOLDLOCK: two concurrent adds cannot create it twice); one that exists is reused. The key is then linked to the chosen ids plus that model through AIAssistant.ApiCredentialModel (the
--     key's restriction: no row = every active model of the provider, script 048). @ReplaceAll = 1 (an edit) replaces the key's rows by exactly the chosen set; 0 (an add) only inserts. @ValidateOnly = 1 checks and writes nothing.
--     WHY @ValidateOnly: usp_CustomerKey_Add reaches usp_ApiCredential_Manage through INSERT ... EXEC, where a ROLLBACK is not allowed, so every expected refusal is found BEFORE the first write; the real call then cannot refuse.
--   AIAssistant.fn_ApiCredential_LimitInfo(@CredentialId): one row: TokenLimit (the active key budget's PeriodGrantedTokens, NULL = no limit), LimitPeriod (PeriodType 1 Total / 2 Monthly, NULL = no limit), TokensUsed (limited:
--     max(PeriodGrantedTokens - BalanceTokens, 0), the tokens used in the current period; unlimited: the weighted tokens of all the key's model calls, 0 when none), TokensRemaining (limited: max(BalanceTokens, 0); NULL = no limit).
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps (1 to 6 of script 050 unchanged except what is marked CHANGED; 7 CHANGED; 8 NEW): 1 = add a key (DefaultNumber.One; CHANGED: the new params
--   @TokenLimit, @LimitPeriod, @ModelIds, @NewModelCode, @NewModelDisplayName are applied in the same transaction; a refusal answers Id -3 (a model is invalid) or -4 (the limit is invalid) and nothing is written; Id and
--   ReplacedKeyId as before), 2 = change the status (Two), 3 = RESERVED (Three; THROW), 4 = get one key for the service (Four, the only action that returns the cipher text; unchanged), 5 = list keys (Five; CHANGED: four columns
--   appended TokenLimit, LimitPeriod, TokensUsed, TokensRemaining; a SECOND result set with the models of the listed keys: KeyId, ModelId, ModelCode, DisplayName, SizeTier), 6 = list all keys (Six; CHANGED: the same four columns
--   appended; result sets: the page, the total count, then the models of the keys of the page), 7 = add a platform key with cipher text (Seven; CHANGED: the same new params, Id -3 and -4 as in 1; -1 provider not active, -2 label
--   exists), 8 = NEW update a key (Eight): @Id, @TokenLimit, @LimitPeriod, @ModelIds, @NewModelCode, @NewModelDisplayName, @UpdatedBy: a FULL REPLACEMENT of the limit (NULL or 0 removes it) and of the model set (none = every model
--   of the provider); one row RowsAffected: 1 done, 0 no such key, -3 a model is invalid, -4 the limit is invalid; an ApiCredentialEvent 'Updated' and a ConfigAuditLog row ('ApiCredential', 'Update') in the same transaction.
-- AIAssistant.usp_CustomerKey_Add (no ActionId, one unit of work): as script 050 with the same five new parameters passed to usp_ApiCredential_Manage ActionId 1; Id = the new key, -1 no account, -2 provider not active (or unknown),
--   -3 a model is invalid, -4 the limit is invalid; ReplacedKeyId as before.
-- Indexes used: IX_AssistantRequest_CredentialId (widened here with WeightedTokens and Source: the all-time tokens of an unlimited key are one index seek), UX_TokenBudget_Scope, PK_ApiCredentialModel, UX_Model_Provider_ModelCode,
--   IX_ApiCredential_AccountId, UX_ApiCredential_Platform_Label, PK_TenantAiAccount, PK_Provider.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the key's all-time tokens are a seek of this index; it was created without included columns by script 006
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AssistantRequest_CredentialId' AND object_id = OBJECT_ID(N'AIAssistant.AssistantRequest'))
    CREATE INDEX IX_AssistantRequest_CredentialId ON AIAssistant.AssistantRequest (CredentialId) INCLUDE (WeightedTokens, Source) WHERE CredentialId IS NOT NULL;
ELSE IF NOT EXISTS (SELECT 1 FROM sys.index_columns AS ic
                    INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                    INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                    WHERE i.name = N'IX_AssistantRequest_CredentialId' AND i.object_id = OBJECT_ID(N'AIAssistant.AssistantRequest') AND ic.is_included_column = 1 AND c.name = N'WeightedTokens')
    CREATE INDEX IX_AssistantRequest_CredentialId ON AIAssistant.AssistantRequest (CredentialId) INCLUDE (WeightedTokens, Source) WHERE CredentialId IS NOT NULL WITH (DROP_EXISTING = ON);
GO

CREATE OR ALTER FUNCTION AIAssistant.fn_ApiCredential_LimitInfo (@CredentialId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN b.Id IS NOT NULL THEN b.PeriodGrantedTokens END AS bigint) AS TokenLimit,
           CAST(CASE WHEN b.Id IS NOT NULL THEN b.PeriodType END AS tinyint) AS LimitPeriod,
           CAST(CASE WHEN b.Id IS NOT NULL THEN CASE WHEN b.PeriodGrantedTokens - b.BalanceTokens > 0 THEN b.PeriodGrantedTokens - b.BalanceTokens ELSE 0 END
                     ELSE ISNULL((SELECT SUM(r.WeightedTokens) FROM AIAssistant.AssistantRequest AS r WHERE r.CredentialId = @CredentialId AND r.Source = 1), 0) END AS bigint) AS TokensUsed,
           CAST(CASE WHEN b.Id IS NOT NULL THEN CASE WHEN b.BalanceTokens > 0 THEN b.BalanceTokens ELSE 0 END END AS bigint) AS TokensRemaining
    FROM (SELECT 1 AS One) AS x
    LEFT JOIN AIAssistant.TokenBudget AS b ON b.ScopeType = 1 AND b.ScopeId = @CredentialId AND b.IsActive = 1
);
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredentialLimit_Apply
    @CredentialId int,
    @TokenLimit   bigint,
    @LimitPeriod  tinyint,
    @ActorId      int,
    @Outcome      int OUTPUT,
    @ValidateOnly bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Outcome = 0;
    DECLARE @Limit bigint = ISNULL(@TokenLimit, 0);
    DECLARE @Period tinyint = CASE WHEN @LimitPeriod IS NULL THEN 1 ELSE @LimitPeriod END;
    IF @Limit < 0 OR @Limit > 1000000000000 OR (@Limit > 0 AND @Period NOT IN (1, 2))
    BEGIN
        SET @Outcome = -4;
        RETURN;
    END;
    IF @ValidateOnly = 1
        RETURN;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @NextMonth datetime2 = DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(@Now), MONTH(@Now), 1));
    DECLARE @BudgetId int, @WasActive bit, @OldBalance bigint, @OldGranted bigint, @OldNextReset datetime2;
    DECLARE @Before nvarchar(max), @After nvarchar(max), @NewBalance bigint, @Used bigint;

    SELECT @BudgetId = b.Id, @WasActive = b.IsActive, @OldBalance = b.BalanceTokens, @OldGranted = b.PeriodGrantedTokens, @OldNextReset = b.NextResetOn
    FROM AIAssistant.TokenBudget AS b WITH (UPDLOCK, HOLDLOCK)
    WHERE b.ScopeType = 1 AND b.ScopeId = @CredentialId;

    IF @Limit = 0
    BEGIN
        -- no limit: an active budget is switched off (the row and its ledger stay); nothing else to do
        IF @BudgetId IS NOT NULL AND @WasActive = 1
        BEGIN
            SELECT @Before = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @BudgetId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE AIAssistant.TokenBudget SET IsActive = 0, UpdatedBy = @ActorId, UpdatedAt = @Now WHERE Id = @BudgetId;
            SELECT @After = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @BudgetId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TokenBudget', CAST(@BudgetId AS nvarchar(50)), N'Update', @Before, @After, @ActorId);
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
        END;
        RETURN;
    END;

    IF @BudgetId IS NULL
    BEGIN
        INSERT INTO AIAssistant.TokenBudget (ScopeType, ScopeId, CountsKeySource, PeriodType, MonthlyAllowance, WarnAtPercent, HardStop, IsActive, BalanceTokens, PeriodGrantedTokens, NextResetOn, CreatedBy)
        VALUES (1, @CredentialId, 1, @Period, CASE WHEN @Period = 2 THEN @Limit END, 80, 1, 1, @Limit, @Limit, CASE WHEN @Period = 2 THEN @NextMonth END, @ActorId);
        SET @BudgetId = CAST(SCOPE_IDENTITY() AS int);
        INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason, CreatedBy)
        VALUES (@BudgetId, CASE WHEN @Period = 2 THEN 5 ELSE 1 END, @Limit, @Limit, CASE WHEN @Period = 2 THEN N'First monthly allowance.' ELSE N'Token limit set.' END, @ActorId);
        SELECT @After = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @BudgetId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
        VALUES (N'TokenBudget', CAST(@BudgetId AS nvarchar(50)), N'Insert', NULL, @After, @ActorId);
        UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
        RETURN;
    END;

    -- an existing budget: keep what was used in the period when it is still active, start fresh when it had been removed
    SET @Used = CASE WHEN @WasActive = 1 THEN @OldGranted - @OldBalance ELSE 0 END;
    SET @NewBalance = @Limit - @Used;
    SELECT @Before = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @BudgetId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
    UPDATE AIAssistant.TokenBudget
    SET PeriodType = @Period, MonthlyAllowance = CASE WHEN @Period = 2 THEN @Limit END,
        NextResetOn = CASE WHEN @Period = 2 THEN CASE WHEN @WasActive = 1 THEN ISNULL(NextResetOn, @NextMonth) ELSE @NextMonth END END,
        ExpiresOn = NULL, PeriodGrantedTokens = @Limit, BalanceTokens = @NewBalance, IsActive = 1, UpdatedBy = @ActorId, UpdatedAt = @Now
    WHERE Id = @BudgetId;
    SELECT @After = (SELECT b.* FROM AIAssistant.TokenBudget AS b WHERE b.Id = @BudgetId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

    IF @NewBalance <> @OldBalance
        INSERT INTO AIAssistant.TokenLedger (BudgetId, EntryType, Tokens, BalanceAfter, Reason, CreatedBy)
        VALUES (@BudgetId, 3, @NewBalance - @OldBalance, @NewBalance, CASE WHEN @WasActive = 1 THEN N'Token limit changed.' ELSE N'Token limit set again.' END, @ActorId);
    IF ISNULL(@Before, N'') <> ISNULL(@After, N'') OR @WasActive = 0
    BEGIN
        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
        VALUES (N'TokenBudget', CAST(@BudgetId AS nvarchar(50)), N'Update', @Before, @After, @ActorId);
        UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
    END;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredentialModel_Apply
    @CredentialId         int,
    @ProviderId           int,
    @ModelIds             nvarchar(max),
    @NewModelCode         nvarchar(100),
    @NewModelDisplayName  nvarchar(100),
    @ReplaceAll           bit,
    @ActorId              int,
    @Outcome              int OUTPUT,
    @ValidateOnly         bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Outcome = 0;
    DECLARE @Ids TABLE (ModelId int NOT NULL PRIMARY KEY);
    DECLARE @Code nvarchar(100) = NULLIF(LTRIM(RTRIM(@NewModelCode)), N'');
    DECLARE @DisplayName nvarchar(100) = ISNULL(NULLIF(LTRIM(RTRIM(@NewModelDisplayName)), N''), @Code);

    -- a token that is not a whole number is invalid, not ignored
    IF EXISTS (SELECT 1 FROM STRING_SPLIT(ISNULL(@ModelIds, N''), N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'' AND TRY_CAST(LTRIM(RTRIM(s.value)) AS int) IS NULL)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;
    INSERT INTO @Ids (ModelId)
    SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) FROM STRING_SPLIT(ISNULL(@ModelIds, N''), N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'';

    IF EXISTS (SELECT 1 FROM @Ids AS i LEFT JOIN AIAssistant.Model AS m ON m.Id = i.ModelId AND m.ProviderId = @ProviderId AND m.IsActive = 1 WHERE m.Id IS NULL)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;

    DECLARE @ExistingId int, @ExistingActive bit;
    IF @Code IS NOT NULL
    BEGIN
        IF @ValidateOnly = 1
            SELECT @ExistingId = m.Id, @ExistingActive = m.IsActive FROM AIAssistant.Model AS m WHERE m.ProviderId = @ProviderId AND m.ModelCode = @Code;
        ELSE
            SELECT @ExistingId = m.Id, @ExistingActive = m.IsActive FROM AIAssistant.Model AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.ProviderId = @ProviderId AND m.ModelCode = @Code;
        IF @ExistingId IS NOT NULL AND @ExistingActive = 0
        BEGIN
            SET @Outcome = -3;
            RETURN;
        END;
    END;
    IF @ValidateOnly = 1
        RETURN;

    DECLARE @After nvarchar(max), @Now datetime2 = SYSUTCDATETIME();
    IF @Code IS NOT NULL
    BEGIN
        IF @ExistingId IS NULL
        BEGIN
            INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SizeTier, IsActive, CreatedBy)
            VALUES (@ProviderId, @Code, @DisplayName, 2, 1, @ActorId);
            SET @ExistingId = CAST(SCOPE_IDENTITY() AS int);
            SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SizeTier, m.IsActive FROM AIAssistant.Model AS m WHERE m.Id = @ExistingId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'Model', CAST(@ExistingId AS nvarchar(50)), N'Insert', NULL, @After, @ActorId);
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
        END;
        IF NOT EXISTS (SELECT 1 FROM @Ids WHERE ModelId = @ExistingId)
            INSERT INTO @Ids (ModelId) VALUES (@ExistingId);
    END;

    DECLARE @ModelsBefore nvarchar(max), @ModelsAfter nvarchar(max);
    SELECT @ModelsBefore = (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = @CredentialId ORDER BY x.ModelId FOR JSON PATH);
    IF @ReplaceAll = 1
        DELETE FROM AIAssistant.ApiCredentialModel WHERE CredentialId = @CredentialId AND ModelId NOT IN (SELECT ModelId FROM @Ids);
    INSERT INTO AIAssistant.ApiCredentialModel (CredentialId, ModelId)
    SELECT @CredentialId, i.ModelId FROM @Ids AS i WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = @CredentialId AND x.ModelId = i.ModelId);
    SELECT @ModelsAfter = (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = @CredentialId ORDER BY x.ModelId FOR JSON PATH);

    IF @ReplaceAll = 1 AND ISNULL(@ModelsBefore, N'') <> ISNULL(@ModelsAfter, N'')
    BEGIN
        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
        VALUES (N'ApiCredentialModel', CAST(@CredentialId AS nvarchar(50)), N'Update', @ModelsBefore, @ModelsAfter, @ActorId);
        UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
    END;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredential_Manage
    @ActionId             int,
    @Id                   int            = NULL,
    @AccountId            int            = NULL,
    @ProviderId           int            = NULL,
    @Source               tinyint        = NULL,
    @Label                nvarchar(100)  = NULL,
    @KeyRef               nvarchar(100)  = NULL,
    @CipherText           varbinary(max) = NULL,
    @MasterKeyId          nvarchar(50)   = NULL,
    @Last4                nvarchar(8)    = NULL,
    @BaseUrl              nvarchar(500)  = NULL,
    @Status               tinyint        = NULL,
    @ExpiresOn            datetime2      = NULL,
    @ModelIds             nvarchar(max)  = NULL,
    @Detail               nvarchar(1000) = NULL,
    @CreatedBy            int            = NULL,
    @UpdatedBy            int            = NULL,
    @IsTest               bit            = 1,
    @PageNumber           int            = 1,
    @PageSize             int            = 10,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0,
    @TokenLimit           bigint         = NULL,
    @LimitPeriod          tinyint        = NULL,
    @NewModelCode         nvarchar(100)  = NULL,
    @NewModelDisplayName  nvarchar(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @After nvarchar(max), @Before nvarchar(max), @Out int;

    IF @ActionId = 1        -- add a key
    BEGIN
        -- every expected refusal is found before the first write (this action is reached through INSERT ... EXEC by usp_CustomerKey_Add, where a ROLLBACK is not allowed)
        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = NULL, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS Id, CAST(NULL AS int) AS ReplacedKeyId;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                      @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS Id, CAST(NULL AS int) AS ReplacedKeyId;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @ReplacedKeyId int;
            IF @Source = 2
            BEGIN
                -- the new client key replaces the account's active (or invalid) client key OF THE SAME PROVIDER only; the account's keys of other providers are not touched
                DECLARE @Replaced TABLE (CredentialId int NOT NULL);
                UPDATE AIAssistant.ApiCredential SET Status = 3, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
                OUTPUT inserted.Id INTO @Replaced (CredentialId)
                WHERE AccountId = @AccountId AND ProviderId = @ProviderId AND Source = 2 AND Status IN (1, 2);
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                SELECT CredentialId, N'Replaced', N'Replaced by a new key.', @CreatedBy FROM @Replaced;
                SELECT @ReplacedKeyId = MAX(CredentialId) FROM @Replaced;
            END;

            INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4, BaseUrl, ExpiresOn, CreatedBy)
            VALUES (CASE WHEN @Source = 2 THEN @AccountId END, @ProviderId, @Source, @Label, CASE WHEN @Source = 1 THEN @KeyRef END, CASE WHEN @Source = 2 THEN @CipherText END,
                    CASE WHEN @Source = 2 THEN @MasterKeyId END, @Last4, @BaseUrl, @ExpiresOn, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- the models the key was bought for (a typed new code is created here), then the key's own token limit
            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @NewId, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                          @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
            EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @NewId, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

            INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Added', @Detail, @CreatedBy);
            SELECT @After = (SELECT k.Id, k.AccountId, k.ProviderId, k.Source, k.Label, k.KeyRef, k.Last4, k.BaseUrl, k.Status, k.ExpiresOn
                             FROM AIAssistant.ApiCredential AS k WHERE k.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'ApiCredential', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;

            COMMIT TRANSACTION;
            SELECT @NewId AS Id, @ReplacedKeyId AS ReplacedKeyId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- change the status of a key
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Before = (SELECT k.Id, k.Status, k.LastValidatedOn FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.ApiCredential
            SET Status = @Status,
                LastValidatedOn = CASE WHEN @IsTest = 1 AND @Status IN (1, 2) THEN SYSUTCDATETIME() ELSE LastValidatedOn END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            DECLARE @Rows int = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                VALUES (@Id, CASE WHEN @IsTest = 1 THEN CASE @Status WHEN 1 THEN N'Tested' WHEN 2 THEN N'Failed' ELSE N'Disabled' END
                                  ELSE CASE @Status WHEN 1 THEN N'Enabled' ELSE N'Disabled' END END, @Detail, @UpdatedBy);

                -- staff enabled a client key: the account keeps ONE active client key PER PROVIDER, so only its other client keys of the SAME provider are disabled (its keys of other providers stay as they are)
                -- (also when a connection test re-activates a key: the one-active-per-provider rule holds for every way a key becomes Active)
                IF @Status = 1
                BEGIN
                    DECLARE @Others TABLE (CredentialId int NOT NULL);
                    UPDATE o SET Status = 3, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                    OUTPUT inserted.Id INTO @Others (CredentialId)
                    FROM AIAssistant.ApiCredential AS o
                    INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = @Id AND k.Source = 2 AND o.AccountId = k.AccountId AND o.ProviderId = k.ProviderId AND o.Source = 2 AND o.Id <> k.Id AND o.Status IN (1, 2);
                    INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy)
                    SELECT CredentialId, N'Replaced', N'Replaced by an enabled key.', @UpdatedBy FROM @Others;
                END;

                SELECT @After = (SELECT k.Id, k.Status, k.LastValidatedOn FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'ApiCredential', CAST(@Id AS nvarchar(50)), N'Status', @Before, @After, @UpdatedBy);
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
    ELSE IF @ActionId = 3   -- reserved: keys are disabled, never deleted
        THROW 50003, 'A key is disabled with Status = 3 and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one key for the service (includes the cipher text)
    BEGIN
        SELECT k.Id, k.AccountId, k.ProviderId, p.Code AS ProviderCode, p.Kind AS ProviderKind, k.Source, k.Label, k.KeyRef, k.CipherText, k.MasterKeyId, k.Last4,
               ISNULL(k.BaseUrl, p.BaseUrl) AS BaseUrl, k.Status, k.LastValidatedOn, k.ExpiresOn
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        WHERE k.Id = @Id;

        SELECT ModelId FROM AIAssistant.ApiCredentialModel WHERE CredentialId = @Id ORDER BY ModelId;
    END
    ELSE IF @ActionId = 5   -- list keys, no key value; then the models of the listed keys
    BEGIN
        SELECT k.Id, k.AccountId, k.ProviderId, p.Name AS ProviderName, k.Source, k.Label, k.KeyRef, k.Last4, k.BaseUrl, k.Status, k.LastValidatedOn, k.ExpiresOn, k.CreatedAt,
               li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
        WHERE (@AccountId IS NULL AND k.Source = 1) OR (@AccountId IS NOT NULL AND k.AccountId = @AccountId)
        ORDER BY k.Id DESC;

        SELECT k.Id AS KeyId, m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.ApiCredentialModel AS cm ON cm.CredentialId = k.Id
        INNER JOIN AIAssistant.Model AS m ON m.Id = cm.ModelId
        WHERE (@AccountId IS NULL AND k.Source = 1) OR (@AccountId IS NOT NULL AND k.AccountId = @AccountId)
        ORDER BY k.Id DESC, ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 6   -- list all keys: one page, then the total count, then the models of the page (no cipher text, no key reference)
    BEGIN
        DECLARE @Page TABLE (Ord int IDENTITY(1, 1) NOT NULL PRIMARY KEY, KeyId int NOT NULL);
        INSERT INTO @Page (KeyId)
        SELECT k.Id
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE (@AccountId IS NULL OR k.AccountId = @AccountId) AND (@ProviderId IS NULL OR k.ProviderId = @ProviderId)
          AND (@Source IS NULL OR k.Source = @Source) AND (@Status IS NULL OR k.Status = @Status)
          AND (@Search IS NULL OR k.Label LIKE @Search + N'%' OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'Label' AND @SortDescending = 1 THEN k.Label END DESC,
                 CASE WHEN @SortBy = N'Label' AND @SortDescending = 0 THEN k.Label END ASC,
                 CASE WHEN @SortBy = N'AccountName' AND @SortDescending = 1 THEN ISNULL(ap.Name, ad.Name) END DESC,
                 CASE WHEN @SortBy = N'AccountName' AND @SortDescending = 0 THEN ISNULL(ap.Name, ad.Name) END ASC,
                 CASE WHEN @SortBy = N'ProviderName' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN @SortBy = N'ProviderName' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN k.Status END DESC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 0 THEN k.Status END ASC,
                 CASE WHEN @SortBy = N'LastValidatedOn' AND @SortDescending = 1 THEN k.LastValidatedOn END DESC,
                 CASE WHEN @SortBy = N'LastValidatedOn' AND @SortDescending = 0 THEN k.LastValidatedOn END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN k.CreatedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'CreatedAt') NOT IN (N'Label', N'AccountName', N'ProviderName', N'Status', N'LastValidatedOn')
                       AND (@SortBy IS NULL OR @SortBy <> N'CreatedAt' OR @SortDescending = 1) THEN k.CreatedAt END DESC,
                 k.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT k.Id, k.AccountId, ISNULL(ap.Name, ad.Name) AS AccountName, k.ProviderId, p.Name AS ProviderName, k.Source, k.Label, k.Last4, k.Status, k.LastValidatedOn, k.ExpiresOn, k.CreatedAt,
               li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
        FROM @Page AS pg
        INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = pg.KeyId
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
        ORDER BY pg.Ord
        OPTION (FORCE ORDER, LOOP JOIN, RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
        LEFT JOIN AIAssistant.TenantAiAccount AS a ON a.Id = k.AccountId
        LEFT JOIN dbo.Diocese AS ad ON ad.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
        WHERE (@AccountId IS NULL OR k.AccountId = @AccountId) AND (@ProviderId IS NULL OR k.ProviderId = @ProviderId)
          AND (@Source IS NULL OR k.Source = @Source) AND (@Status IS NULL OR k.Status = @Status)
          AND (@Search IS NULL OR k.Label LIKE @Search + N'%' OR ISNULL(ap.Name, ad.Name) LIKE @Search + N'%')
        OPTION (RECOMPILE);

        SELECT pg.KeyId, m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier
        FROM @Page AS pg
        INNER JOIN AIAssistant.ApiCredentialModel AS cm ON cm.CredentialId = pg.KeyId
        INNER JOIN AIAssistant.Model AS m ON m.Id = cm.ModelId
        ORDER BY pg.Ord, ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 7   -- add a platform key whose value is stored as cipher text
    BEGIN
        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = NULL, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS Id;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                      @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0 AND EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
        BEGIN
            SELECT @Out AS Id;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WITH (UPDLOCK, HOLDLOCK) WHERE Source = 1 AND ProviderId = @ProviderId AND Label = @Label)
                SET @NewId = -2;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.ApiCredential (AccountId, ProviderId, Source, Label, KeyRef, CipherText, MasterKeyId, Last4, BaseUrl, ExpiresOn, CreatedBy)
                VALUES (NULL, @ProviderId, 1, @Label, NULL, @CipherText, @MasterKeyId, @Last4, @BaseUrl, @ExpiresOn, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @NewId, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                              @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
                IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
                EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @NewId, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT;
                IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Added', @Detail, @CreatedBy);
                SELECT @After = (SELECT k.Id, k.AccountId, k.ProviderId, k.Source, k.Label, k.Last4, k.BaseUrl, k.Status, k.ExpiresOn
                                 FROM AIAssistant.ApiCredential AS k WHERE k.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'ApiCredential', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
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
    ELSE IF @ActionId = 8   -- update a key: its token limit and its models (a full replacement)
    BEGIN
        DECLARE @KeyProviderId int;
        SELECT @KeyProviderId = k.ProviderId FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id;
        IF @KeyProviderId IS NULL
        BEGIN
            SELECT CAST(0 AS int) AS RowsAffected;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS RowsAffected;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                      @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS RowsAffected;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Before = (SELECT k.Id, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                              FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                          @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
            EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

            UPDATE AIAssistant.ApiCredential SET UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            SELECT @After = (SELECT k.Id, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                             FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@Id, N'Updated', ISNULL(@Detail, N'Token limit and models saved.'), @UpdatedBy);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'ApiCredential', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;

            COMMIT TRANSACTION;
            SELECT CAST(1 AS int) AS RowsAffected;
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

CREATE OR ALTER PROCEDURE AIAssistant.usp_CustomerKey_Add
    @AccountId            int,
    @ProviderId           int,
    @Label                nvarchar(100),
    @CipherText           varbinary(max),
    @MasterKeyId          nvarchar(50),
    @Last4                nvarchar(8),
    @CreatedBy            int,
    @TokenLimit           bigint        = NULL,
    @LimitPeriod          tinyint       = NULL,
    @ModelIds             nvarchar(max) = NULL,
    @NewModelCode         nvarchar(100) = NULL,
    @NewModelDisplayName  nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId)
    BEGIN
        SELECT CAST(-1 AS int) AS Id, CAST(NULL AS int) AS ReplacedKeyId;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId AND IsActive = 1)
    BEGIN
        SELECT CAST(-2 AS int) AS Id, CAST(NULL AS int) AS ReplacedKeyId;
        RETURN;
    END;

    -- the limit and the models are checked before anything is written
    DECLARE @Out int;
    EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = NULL, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
    IF @Out < 0
    BEGIN
        SELECT @Out AS Id, CAST(NULL AS int) AS ReplacedKeyId;
        RETURN;
    END;
    EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName,
                                                  @ReplaceAll = 0, @ActorId = @CreatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
    IF @Out < 0
    BEGIN
        SELECT @Out AS Id, CAST(NULL AS int) AS ReplacedKeyId;
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Added TABLE (Id int NOT NULL, ReplacedKeyId int NULL);
        INSERT INTO @Added (Id, ReplacedKeyId)
        EXEC AIAssistant.usp_ApiCredential_Manage @ActionId = 1, @AccountId = @AccountId, @ProviderId = @ProviderId, @Source = 2, @Label = @Label, @CipherText = @CipherText,
                                                  @MasterKeyId = @MasterKeyId, @Last4 = @Last4, @CreatedBy = @CreatedBy, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod,
                                                  @ModelIds = @ModelIds, @NewModelCode = @NewModelCode, @NewModelDisplayName = @NewModelDisplayName;
        DECLARE @NewId int = (SELECT TOP (1) Id FROM @Added), @ReplacedKeyId int = (SELECT TOP (1) ReplacedKeyId FROM @Added);

        IF EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId AND KeyMode <> 2)
        BEGIN
            DECLARE @Before nvarchar(max) = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @AccountId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE AIAssistant.TenantAiAccount SET KeyMode = 2, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AccountId;
            DECLARE @After nvarchar(max) = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @AccountId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
            VALUES (@AccountId, N'Updated', N'Key mode set to the customer''s own key.', @CreatedBy);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TenantAiAccount', CAST(@AccountId AS nvarchar(50)), N'Update', @Before, @After, @CreatedBy);
        END;

        COMMIT TRANSACTION;
        SELECT @NewId AS Id, @ReplacedKeyId AS ReplacedKeyId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- the key lists of a customer (script 051) get the limit columns, appended at the end of the column list
CREATE OR ALTER FUNCTION AIAssistant.fn_AccountKey_List (@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT k.Id AS KeyId, CAST(k.Source AS tinyint) AS Source, k.ProviderId, p.Name AS ProviderName, p.Kind AS ProviderKind, k.Label, k.Last4, k.Status,
           CAST(1 AS bit) AS IsLinkActive, k.ExpiresOn, k.LastValidatedOn, k.CreatedAt,
           (SELECT COUNT(1) FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id) AS ModelCount,
           ISNULL(u.IsUsedForProvider, CAST(0 AS bit)) AS UsedForProvider,
           li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
    FROM AIAssistant.ApiCredential AS k
    INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
    LEFT JOIN AIAssistant.fn_AccountKey_Usable(@AccountId) AS u ON u.CredentialId = k.Id
    CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
    WHERE k.AccountId = @AccountId AND k.Source = 2
    UNION ALL
    SELECT k.Id, CAST(k.Source AS tinyint), k.ProviderId, p.Name, p.Kind, k.Label, k.Last4, k.Status,
           l.IsActive, k.ExpiresOn, k.LastValidatedOn, k.CreatedAt,
           (SELECT COUNT(1) FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = k.Id),
           ISNULL(u.IsUsedForProvider, CAST(0 AS bit)),
           li.TokenLimit, li.LimitPeriod, li.TokensUsed, li.TokensRemaining
    FROM AIAssistant.TenantAiAccountKey AS l
    INNER JOIN AIAssistant.ApiCredential AS k ON k.Id = l.CredentialId
    INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId
    LEFT JOIN AIAssistant.fn_AccountKey_Usable(@AccountId) AS u ON u.CredentialId = k.Id
    CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li
    WHERE l.AccountId = @AccountId
);
GO

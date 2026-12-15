-- AIAssistant script 013: the procedures of the AI Keys page (keys, their token limit and models, the client key save).
-- usp_ApiCredentialLimit_Apply and usp_ApiCredentialModel_Apply are internal helpers; usp_ApiCredential_Manage and usp_CustomerKey_Add are called by the API.
-- Depends on: 004, 005, 010.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_ApiCredentialLimit_Apply
-- ======================================================================================================================================================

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

-- ======================================================================================================================================================
-- usp_ApiCredentialModel_Apply
-- ======================================================================================================================================================

-- AIAssistant service, step 71: SEVERAL NEW MODEL CODES ON ONE KEY (owner / frontend change 2026-12-09: the key dialog lets staff type several model codes at once; each code that does not exist for the key's
-- provider is created as an active model, the rest are reused). Safe to run more than once. Depends on 002, 022, 041, 053.
-- Script 053 created AIAssistant.usp_ApiCredentialModel_Apply, usp_ApiCredential_Manage and usp_CustomerKey_Add with ONE typed code (@NewModelCode) and its display name (@NewModelDisplayName); this script
-- re-creates all three (CREATE OR ALTER) with ONE list parameter instead, so no applied script is edited. The two old parameters are GONE (the display name of a new model is its code; staff rename it on AI Providers & Models).
-- Running 053 again after this script would bring the old signatures back: apply the scripts in number order (Apply-AIAssistantScripts.ps1 does).
--
-- AIAssistant.usp_ApiCredentialModel_Apply(@CredentialId, @ProviderId, @ModelIds, @NewModelCodes, @ReplaceAll, @ActorId, @Outcome OUTPUT, @ValidateOnly = 0): no ActionId (single purpose), NO TRANSACTION of its own
--   (the caller wraps it, XACT_ABORT ON). @ModelIds is a comma list of ids (empty or NULL = none), as before. @NewModelCodes is a COMMA LIST of model codes (empty or NULL = none): it is split with STRING_SPLIT, never
--   concatenated into SQL text, and EVERY code is validated here again (the API validator is the first line, this is the second):
--     each token is trimmed (spaces) and must be 1 to 100 characters, start with a letter or digit and hold only letters, digits and . _ : / - (the hyphen is written first in the LIKE set, where it is a literal; the pattern ^[A-Za-z0-9][A-Za-z0-9._:/\-]*$ of the AI Providers page; the
--     comma, the separator, can never be part of a code; checked in a binary collation so a letter range cannot match an accented letter); at most 20 codes; the codes distinct without regard to case; and
--     the ids plus the codes at most 50 in total (the models of one key). Anything else = @Outcome -3 and NOTHING is written.
--   Each code that does not exist for @ProviderId is CREATED as an active AIAssistant.Model (SizeTier 2 Medium, display name = the code, no price, no limits) with one ConfigAuditLog row per model and ONE
--   ConfigVersion bump, under UPDLOCK, HOLDLOCK (two concurrent adds cannot create the same code twice); a code that exists and is ACTIVE is reused; a code that exists but is INACTIVE = -3 (staff reactivate it first).
--   The key is then linked to the chosen ids plus all those models through AIAssistant.ApiCredentialModel (the key's restriction: no row = every active model of the provider, script 048). @ReplaceAll = 1 (an edit)
--   replaces the key's rows by exactly that set; 0 (an add) only inserts. @ValidateOnly = 1 checks and writes nothing (usp_CustomerKey_Add reaches usp_ApiCredential_Manage through INSERT ... EXEC, where a ROLLBACK is
--   not allowed, so every expected refusal is found BEFORE the first write).
--   @Outcome 0 ok, -3 a model id or a code is invalid (see above).
-- AIAssistant.usp_ApiCredential_Manage: ActionIds 1 to 8 exactly as in script 053 (1 add, 2 status, 3 RESERVED, 4 get one for the service, 5 list, 6 list all, 7 add a platform key, 8 update a key; unknown = THROW); the only
--   change is the parameter: @NewModelCodes nvarchar(max) replaces @NewModelCode and @NewModelDisplayName, passed to usp_ApiCredentialModel_Apply. Id / RowsAffected -3 now also means a bad or duplicate code, more than
--   20 codes or more than 50 models.
-- AIAssistant.usp_CustomerKey_Add (no ActionId, one unit of work): as script 053 with @NewModelCodes in place of the two old parameters.
-- Indexes used: PK_ApiCredentialModel, UX_Model_Provider_ModelCode (the existence check and the duplicate guard), PK_Model, IX_ApiCredential_AccountId, PK_TenantAiAccount, PK_Provider.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_ApiCredentialModel_Apply
    @CredentialId   int,
    @ProviderId     int,
    @ModelIds       nvarchar(max),
    @NewModelCodes  nvarchar(max),
    @ReplaceAll     bit,
    @ActorId        int,
    @Outcome        int OUTPUT,
    @ValidateOnly   bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Outcome = 0;
    DECLARE @Ids TABLE (ModelId int NOT NULL PRIMARY KEY);
    DECLARE @Raw TABLE (Code nvarchar(max) NOT NULL);
    DECLARE @Codes TABLE (Code nvarchar(100) NOT NULL PRIMARY KEY);

    -- a token of the id list that is not a whole number is invalid, not ignored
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

    -- the typed codes: split, trim, then validate EVERY token (an empty token, one that is too long, one with a character a code never has, a repeat without regard to case)
    IF LTRIM(RTRIM(ISNULL(@NewModelCodes, N''))) <> N''
        INSERT INTO @Raw (Code) SELECT LTRIM(RTRIM(s.value)) FROM STRING_SPLIT(@NewModelCodes, N',') AS s;

    IF (SELECT COUNT(1) FROM @Raw) > 20
       OR EXISTS (SELECT 1 FROM @Raw AS r
                  WHERE r.Code = N'' OR LEN(r.Code) > 100
                     OR r.Code COLLATE Latin1_General_BIN2 NOT LIKE N'[A-Za-z0-9]%'
                     OR r.Code COLLATE Latin1_General_BIN2 LIKE N'%[^-A-Za-z0-9._:/]%')
       OR EXISTS (SELECT 1 FROM @Raw AS r GROUP BY r.Code COLLATE Latin1_General_100_CI_AS HAVING COUNT(1) > 1)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;
    INSERT INTO @Codes (Code) SELECT r.Code FROM @Raw AS r;

    -- the models of one key: the chosen ids plus the typed codes, at most 50
    IF (SELECT COUNT(1) FROM @Ids) + (SELECT COUNT(1) FROM @Codes) > 50
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;

    -- a typed code that exists for the provider must be active (an inactive model is reactivated by staff first)
    IF EXISTS (SELECT 1 FROM @Codes AS c INNER JOIN AIAssistant.Model AS m ON m.ProviderId = @ProviderId AND m.ModelCode = c.Code WHERE m.IsActive = 0)
    BEGIN
        SET @Outcome = -3;
        RETURN;
    END;
    IF @ValidateOnly = 1
        RETURN;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @Created TABLE (ModelId int NOT NULL, ModelCode nvarchar(100) NOT NULL);
    IF EXISTS (SELECT 1 FROM @Codes)
    BEGIN
        -- lock the provider's code range, create the codes that do not exist yet (set-based, one statement), then link every code to the key
        INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SizeTier, IsActive, CreatedBy)
        OUTPUT inserted.Id, inserted.ModelCode INTO @Created (ModelId, ModelCode)
        SELECT @ProviderId, c.Code, c.Code, 2, 1, @ActorId
        FROM @Codes AS c
        WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.Model AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.ProviderId = @ProviderId AND m.ModelCode = c.Code);

        IF EXISTS (SELECT 1 FROM @Created)
        BEGIN
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'Model', CAST(m.Id AS nvarchar(50)), N'Insert', NULL,
                   (SELECT m2.Id, m2.ProviderId, m2.ModelCode, m2.DisplayName, m2.SizeTier, m2.IsActive FROM AIAssistant.Model AS m2 WHERE m2.Id = m.Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @ActorId
            FROM AIAssistant.Model AS m
            INNER JOIN @Created AS cr ON cr.ModelId = m.Id;
            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = @Now WHERE Id = 1;
        END;

        INSERT INTO @Ids (ModelId)
        SELECT m.Id
        FROM @Codes AS c
        INNER JOIN AIAssistant.Model AS m ON m.ProviderId = @ProviderId AND m.ModelCode = c.Code
        WHERE NOT EXISTS (SELECT 1 FROM @Ids AS i WHERE i.ModelId = m.Id);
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

-- ======================================================================================================================================================
-- usp_ApiCredential_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_ApiCredential_Manage: API keys (platform key catalogue and the client keys of the accounts). Safe to run more than once.
-- Depends on 004. The cipher text is written only here (ActionId 1) and read only by ActionId 4, which the SERVICE uses to decrypt for a model call; no list returns it,
-- and neither the history nor the audit row ever contains it.
-- @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One): a client key replaces the account's active client key (the old one becomes
--   Disabled with a 'Replaced' event, it is never deleted), 2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; a status of Active or Invalid also
--   stamps LastValidatedOn, because those come from a connection test), 3 = RESERVED (Three; keys are disabled, never deleted: the action ends in THROW),
--   4 = get one key for use by the service (Four): two result sets: the key with its provider (including the cipher text), then its allowed model ids,
--   5 = list keys (Five): a platform key list when @AccountId is NULL, otherwise the keys of that account; no key value is returned. Bounded and tiny (a few keys per
--   account, a few platform keys): it returns the whole list.
-- Every change writes an ApiCredentialEvent row and an audit row (without the cipher text) and bumps ConfigVersion. @ModelIds is a comma separated list; empty = every
-- active model of the provider.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef.

-- AIAssistant.usp_ApiCredential_Manage, step 20: the key lifecycle of the AI Keys page of the Acutis portal (menu feature 22). Safe to run more than once. Depends on 004, 009.
-- Script 009 created this procedure; this script re-creates it (CREATE OR ALTER) with every action of 009 unchanged except as noted, so no applied script is edited:
--   * ActionId 2 (status) takes a new @IsTest bit, default 1 = the old behaviour (the status comes from a connection test: Active and Invalid stamp LastValidatedOn). A staff action
--     passes @IsTest = 0: nothing is stamped (staff enabling a key does not prove the key works), the event is 'Enabled' (Status 1) or 'Disabled' (Status 3), and enabling a CLIENT key
--     disables the account's other active or invalid client keys (event 'Replaced'), so an account never has two active client keys.
--   * ActionId 6 (new) lists ALL keys, platform and client, one page then the total count.
-- The cipher text, the master key id and the name of the settings entry (KeyRef) are never returned by any list; no history or audit row holds the cipher text.
--
-- @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One): a client key replaces the account's active client key (the old one becomes Disabled with a 'Replaced'
--   event, it is never deleted), 2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; returns RowsAffected, 0 when no such key), 3 = RESERVED (Three; keys are disabled,
--   never deleted: the action ends in THROW), 4 = get one key for use by the service (Four): two result sets: the key with its provider (including the cipher text), then its allowed model
--   ids, 5 = list keys (Five): a platform key list when @AccountId is NULL, otherwise the keys of that account; no key value is returned; bounded and tiny: the whole list,
--   6 = list all keys (Six): one page then the total count; filters @AccountId (NULL = every account and the platform keys), @ProviderId, @Source (1 platform, 2 client), @Status
--   (1 Active, 2 Invalid, 3 Disabled); @Search is a prefix of the label or of the account name; sort whitelist Label, AccountName, ProviderName, Status, LastValidatedOn, CreatedAt
--   (default CreatedAt, newest first), Id as the tie-breaker.
-- Every change writes an ApiCredentialEvent row and an audit row (without the cipher text) and bumps ConfigVersion. @ModelIds is a comma separated list; empty = every
-- active model of the provider.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef, IX_ApiCredential_ProviderId. The list of ALL keys is a few hundred rows
-- (one per account plus the platform keys), so it reads the table once.

-- AIAssistant service, step 46: A PLATFORM KEY CAN BE ADDED FROM THE SCREEN (owner decision 2026-12-08: "where do I add a Platform Key?"). Safe to run more than once. Depends on 004, 009, 020.
-- Until now a platform key was only a NAME (KeyRef) in the database plus a value in user secrets (AIPlatformKeys:Keys:{KeyRef}); nothing created the row. Now staff add one on the AI Keys page and its VALUE is stored
-- ENCRYPTED in the database exactly like a client key (AES-256-GCM made by the service with the master key from user secrets; the cipher text is bound to its provider and master key id as associated data:
-- platform|{ProviderId}|{MasterKeyId}); no secret is needed in user secrets any more. The old route (KeyRef plus a settings value) keeps working.
--   1. CK_ApiCredential_Value is relaxed: a Source 1 (platform) row is valid with EITHER (KeyRef set, no cipher text) OR (cipher text, MasterKeyId and Last4 set, KeyRef NULL); either way it has no AccountId.
--      A Source 2 (client) row is unchanged: cipher text, no KeyRef, an account.
--   1b. UX_ApiCredential_Platform_KeyRef is re-created as a filtered unique index on KeyRef WHERE Source = 1 AND KeyRef IS NOT NULL: a platform key kept as cipher text has no KeyRef, and several of them must be allowed.
--   2. UX_ApiCredential_Platform_Label: one platform key label per provider (the filtered unique index is only created when no duplicate exists yet; the procedure refuses a duplicate either way).
--   3. usp_ApiCredential_Manage is re-created (CREATE OR ALTER) with every action of script 020 unchanged and ONE addition. Choice: a NEW ActionId rather than extending ActionId 1, because ActionId 1 has
--      no refusal codes and its platform branch is the KeyRef route that must keep working byte for byte; the new action has its own, and its own refusals.
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One): a client key replaces the account's active client key (the old one becomes Disabled with a
--   'Replaced' event, it is never deleted); a platform key by KeyRef, 2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; returns RowsAffected, 0 when no such key; @IsTest = 1 stamps LastValidatedOn),
--   3 = RESERVED (Three; keys are disabled, never deleted: the action ends in THROW), 4 = get one key for use by the service (Four): two result sets: the key with its provider (including the cipher text, the
--   KeyRef and the master key id), then its allowed model ids, 5 = list keys (Five): a platform key list when @AccountId is NULL, otherwise the keys of that account; no key value is returned; bounded and tiny,
--   6 = list all keys (Six): one page then the total count; filters @AccountId, @ProviderId, @Source, @Status; @Search is a prefix of the label or of the account name; sort whitelist Label, AccountName, ProviderName,
--   Status, LastValidatedOn, CreatedAt (default CreatedAt, newest first), Id as the tie-breaker,
--   7 = NEW (Seven): add a PLATFORM key with cipher text: @ProviderId (an ACTIVE provider, else Id -1), @Label (unique among the platform keys of that provider, else Id -2, checked under UPDLOCK, HOLDLOCK inside the
--   transaction), @CipherText, @MasterKeyId, @Last4; no account, no KeyRef; an Added event and an audit row (without the cipher text) are written and ConfigVersion bumped; returns the new Id.
-- The cipher text, the master key id and the name of the settings entry (KeyRef) are never returned by any list; no history or audit row holds the cipher text.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef, UX_ApiCredential_Platform_Label, IX_ApiCredential_ProviderId.

-- AIAssistant service, step 50: MANY OWN KEYS PER CUSTOMER, AT MOST ONE ACTIVE PER PROVIDER (owner decision 2026-12-08, see script 047). Safe to run more than once. Depends on 009, 015, 020, 046, 047.
-- Scripts 009, 020 and 046 created AIAssistant.usp_ApiCredential_Manage and script 015 AIAssistant.usp_CustomerKey_Add; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps (all of script 046 unchanged except the two marked CHANGED): 1 = add a key (DefaultNumber.One): CHANGED: a client key replaces ONLY the
--   account's active (or invalid) client key OF THE SAME PROVIDER (the old one becomes Disabled with a 'Replaced' event, it is never deleted; the account's keys of other providers are not touched, so a customer can hold
--   a Gemini key and a Grok key at the same time); the result row now has two columns: Id (the new key) and ReplacedKeyId (the key that was replaced, the newest when there were several, NULL when none); a platform key by KeyRef,
--   2 = change the status of a key (Two: 1 Active, 2 Invalid, 3 Disabled; RowsAffected, 0 when no such key; @IsTest = 1 stamps LastValidatedOn): CHANGED: when the key becomes Active (a staff enable or a connection test that
--   re-activates a disabled key) the account's OTHER client keys of the SAME PROVIDER that are Active or Invalid are disabled with a 'Replaced' event (before: every other client key of the account),
--   3 = RESERVED (Three; keys are disabled, never deleted: THROW), 4 = get one key for use by the service (Four, the only action that returns the cipher text), 5 = list keys (Five), 6 = list all keys (Six: one page then the
--   total count), 7 = add a platform key with cipher text (Seven; Id -1 provider not active, -2 label exists).
-- AIAssistant.usp_CustomerKey_Add (no ActionId, one unit of work): adds a client key through usp_ApiCredential_Manage ActionId 1 (so ONLY the previous key of the same provider is replaced), sets the account's KeyMode to 2 (the column
--   is kept for compatibility and means only "the account has an own key"; no access rule reads it) with a TenantAiAccountEvent row and a before/after ConfigAuditLog row when it changed. Result: one row with Id (the new key id, -1 = no such
--   account, -2 = the provider does not exist or is not active) and ReplacedKeyId (the key it replaced, or NULL). The cipher text is made by the service; the plain key never reaches SQL Server; no history or audit row holds it.
-- Indexes used: IX_ApiCredential_AccountId, IX_ApiCredentialEvent_CredentialId, UX_ApiCredential_Platform_KeyRef, UX_ApiCredential_Platform_Label, IX_ApiCredential_ProviderId, PK_TenantAiAccount, PK_Provider.

-- AIAssistant service, step 74: EDIT THE WHOLE KEY (owner request 2026-12-10: the key dialog "Edit Limit And Models" becomes "Edit Key" and also changes the label and the key value). Safe to run more than once.
-- Depends on 002, 004, 046, 053 and 071 (apply the scripts in number order: Apply-AIAssistantScripts.ps1 -Mode Apply -FromNumber 73 applies 073 and this one).
-- Script 071 created AIAssistant.usp_ApiCredential_Manage; this script re-creates it (CREATE OR ALTER) so no applied script is edited. Only ActionId 8 changes and ActionId 9 is new; the parameters of the
-- procedure are exactly those of script 071 (@Label, @CipherText, @MasterKeyId and @Last4 were already there for the add). usp_ApiCredentialModel_Apply, usp_ApiCredentialLimit_Apply and usp_CustomerKey_Add are NOT touched.
-- Running 071 again after this script would bring the old ActionId 8 back: apply in number order.
--
-- AIAssistant.usp_ApiCredential_Manage. @ActionId, in ascending order with no gaps: 1 = add a key (DefaultNumber.One), 2 = status (Two), 3 = RESERVED (Three: a key is never deleted), 4 = get one for the service
--   with its cipher text (Four), 5 = list the keys of one account or the platform keys (Five), 6 = list all keys, one page (Six), 7 = add a platform key (Seven), 8 = EDIT A KEY (Eight, CHANGED), 9 = get the
--   header of a key for the edit (Nine, NEW); any other value = THROW 50001. ActionIds 1 to 7 are exactly as in script 071.
--   8 = edit a key, ONE transaction. @Id = the key, @UpdatedBy = the staff user. It is a full replacement of the token limit (@TokenLimit, @LimitPeriod) and of the model set (@ModelIds, @NewModelCodes), as in 071, and since
--       this script also of:
--       @Label       NULL = keep the stored label; otherwise trimmed. Blank = -5. A PLATFORM key refuses a label another platform key of the same provider already has (-2, checked under UPDLOCK, HOLDLOCK like the add);
--                    a client key has no such rule (the add has none).
--       @CipherText  NULL = keep the stored key. A value replaces the key: it needs @MasterKeyId and @Last4 too (otherwise -6; nothing is written), the new CipherText, MasterKeyId and Last4 are stored,
--                    LastValidatedOn is cleared (the new key is untested), an Invalid key becomes Active again and a Disabled key stays Disabled; a platform key that was only a name (KeyRef) becomes a stored key
--                    (KeyRef NULL, the check constraint CK_ApiCredential_Value of script 046). The cipher text is bound by the SERVICE to the key's owner (AES-GCM associated data) before it gets here; this procedure
--                    never sees a plain key. NEITHER THE CIPHER TEXT NOR THE KEY APPEARS in the audit row, the key event or any result set.
--       Result (one row, RowsAffected): 1 done, 0 no such key, -2 a platform key of the provider already has the label, -3 a model is invalid, -4 the limit is invalid, -5 the label is blank, -6 the key value is incomplete.
--       Audit: one ConfigAuditLog row (Before and After JSON: Id, Label, Last4, Status, TokenLimit, LimitPeriod, ModelIds; no cipher text), one ApiCredentialEvent 'Updated' and, when the key value was replaced, one
--       ApiCredentialEvent 'KeyReplaced' ("The key value was replaced."); ConfigVersion is bumped once.
--   9 = get the header of a key for the edit (no cipher text): Id, AccountId, ProviderId, Source, Label; no row when the key does not exist. The service needs it to bind the new cipher text to the right owner.
-- Indexes used: PK_ApiCredential, UX_ApiCredential_Platform_Label (the label check), PK_ApiCredentialModel, UX_Model_Provider_ModelCode, PK_Model.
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
    @NewModelCodes        nvarchar(max)  = NULL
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
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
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
            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @NewId, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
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
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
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

                EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @NewId, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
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
    ELSE IF @ActionId = 8   -- edit a key: label, key value, token limit and models, one transaction
    BEGIN
        DECLARE @KeyProviderId int, @KeySource tinyint;
        SELECT @KeyProviderId = k.ProviderId, @KeySource = k.Source FROM AIAssistant.ApiCredential AS k WHERE k.Id = @Id;
        IF @KeyProviderId IS NULL
        BEGIN
            SELECT CAST(0 AS int) AS RowsAffected;
            RETURN;
        END;

        -- the label (NULL = keep it; blank is refused) and the key value (NULL = keep it; a value needs its master key id and last characters) are checked before anything is written
        SET @Label = LTRIM(RTRIM(@Label));
        IF @Label IS NOT NULL AND @Label = N''
        BEGIN
            SELECT CAST(-5 AS int) AS RowsAffected;
            RETURN;
        END;
        IF @CipherText IS NOT NULL AND (DATALENGTH(@CipherText) = 0 OR ISNULL(@MasterKeyId, N'') = N'' OR ISNULL(@Last4, N'') = N'')
        BEGIN
            SELECT CAST(-6 AS int) AS RowsAffected;
            RETURN;
        END;

        EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS RowsAffected;
            RETURN;
        END;
        EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                      @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT, @ValidateOnly = 1;
        IF @Out < 0
        BEGIN
            SELECT @Out AS RowsAffected;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- a platform key keeps a label that is unique within its provider (the same rule and the same lock as the add)
            IF @KeySource = 1 AND @Label IS NOT NULL
               AND EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WITH (UPDLOCK, HOLDLOCK) WHERE Source = 1 AND ProviderId = @KeyProviderId AND Label = @Label AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CAST(-2 AS int) AS RowsAffected;
                RETURN;
            END;

            SELECT @Before = (SELECT k.Id, k.Label, k.Last4, k.Status, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                              FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = @Id, @ProviderId = @KeyProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
                                                          @ReplaceAll = 1, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The model check passed before the write and failed inside the transaction.', 1;
            EXEC AIAssistant.usp_ApiCredentialLimit_Apply @CredentialId = @Id, @TokenLimit = @TokenLimit, @LimitPeriod = @LimitPeriod, @ActorId = @UpdatedBy, @Outcome = @Out OUTPUT;
            IF @Out < 0 THROW 50004, 'The limit check passed before the write and failed inside the transaction.', 1;

            -- the label and, when a new key value came, the key: its validation time is cleared (it is untested), an Invalid key is Active again and a Disabled key stays Disabled
            UPDATE AIAssistant.ApiCredential
            SET Label = ISNULL(@Label, Label),
                CipherText = ISNULL(@CipherText, CipherText),
                MasterKeyId = CASE WHEN @CipherText IS NOT NULL THEN @MasterKeyId ELSE MasterKeyId END,
                Last4 = CASE WHEN @CipherText IS NOT NULL THEN @Last4 ELSE Last4 END,
                KeyRef = CASE WHEN @CipherText IS NOT NULL THEN NULL ELSE KeyRef END,
                LastValidatedOn = CASE WHEN @CipherText IS NOT NULL THEN NULL ELSE LastValidatedOn END,
                Status = CASE WHEN @CipherText IS NOT NULL AND Status = 2 THEN CAST(1 AS tinyint) ELSE Status END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            SELECT @After = (SELECT k.Id, k.Label, k.Last4, k.Status, li.TokenLimit, li.LimitPeriod, (SELECT x.ModelId FROM AIAssistant.ApiCredentialModel AS x WHERE x.CredentialId = k.Id ORDER BY x.ModelId FOR JSON PATH) AS ModelIds
                             FROM AIAssistant.ApiCredential AS k CROSS APPLY AIAssistant.fn_ApiCredential_LimitInfo(k.Id) AS li WHERE k.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@Id, N'Updated', ISNULL(@Detail, N'Key details saved.'), @UpdatedBy);
            IF @CipherText IS NOT NULL
                INSERT INTO AIAssistant.ApiCredentialEvent (CredentialId, EventType, Detail, ChangedBy) VALUES (@Id, N'KeyReplaced', N'The key value was replaced.', @UpdatedBy);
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
    ELSE IF @ActionId = 9   -- the header of a key for the edit: who owns it and what it is called, never the cipher text
    BEGIN
        SELECT k.Id, k.AccountId, k.ProviderId, k.Source, k.Label
        FROM AIAssistant.ApiCredential AS k
        WHERE k.Id = @Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_CustomerKey_Add
-- ======================================================================================================================================================

-- AIAssistant.usp_CustomerKey_Add: the "Save key" button of the AI Keys page: adds the client key of an AI Customer. Safe to run more than once.
-- Depends on 003, 004, 007 and 009. It is one unit of work: the key is added through AIAssistant.usp_ApiCredential_Manage ActionId 1 (Source 2: the account's active client key
-- is replaced, the old one is kept Disabled) and, when the account does not use its own key yet, its KeyMode becomes 2 (client key) in the same transaction, with a history row
-- (TenantAiAccountEvent) and a before/after audit row (ConfigAuditLog). The cipher text is written only through ActionId 1 and never appears in a history or audit row.
-- The cipher text is made by the SERVICE (AES-GCM with the master key from settings); the plain key never reaches SQL Server.
-- Result: one row with Id = the new key id, or -1 = the account does not exist, -2 = the provider does not exist or is not active.
-- Indexes used: PK_TenantAiAccount, PK_Provider.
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
    @NewModelCodes        nvarchar(max) = NULL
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
    EXEC AIAssistant.usp_ApiCredentialModel_Apply @CredentialId = NULL, @ProviderId = @ProviderId, @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes,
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
                                                  @ModelIds = @ModelIds, @NewModelCodes = @NewModelCodes;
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

-- AIAssistant script 015: may this user use the assistant now, with which account, key and model.
-- usp_Access_Resolve, usp_Access_ResolveAccount.
-- Depends on: 003 to 005, 010, 014.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_Access_Resolve
-- ======================================================================================================================================================

-- AIAssistant.usp_Access_Resolve: may this signed-in user use the assistant right now, and with which account, key and model? Safe to run more than once.
-- Called by the service before every model call with the diocese, parish and user of the VERIFIED token (never values sent by the browser). It answers one row and
-- one list of budgets. Depends on 003, 004, 005, 007 to 010.
-- The chain, first failure wins (ReasonCode): 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 NoBudget, 8 NoModel.
--   Account: a user of a parish uses the parish's OWN row when there is one (enabled or not: a disabled parish row opts the parish out, even if its diocese covers parishes);
--   without a parish row the diocese account is used when its ApplyToChildParishes = 1; a diocese-level user uses the diocese account.
--   User: AllowAllUsers = 1, or an allowed row of TenantAiUserAccess; the user must be active.
--   Key: KeyMode 1 uses the account's platform key, KeyMode 2 its active client key; when the client key is missing or invalid and FallbackToPlatform = 1 the platform
--   key is used. There is no silent fallback otherwise. A key must be Active and not past ExpiresOn.
--   Model: the active model of the key's provider named by the setting DefaultModelCode when the key allows it, otherwise the lowest Id the key allows.
--   Budgets: the key's budget, the parish budget and the diocese budget (the last two count the key source per CountsKeySource). A budget with HardStop = 1 and a balance
--   below the setting MinReserveTokens blocks (6). A platform key (bought by OptionC) with no budget at all is refused (7); a client key with no budget is not limited.
-- Budgets that are due (monthly reset, prepaid expiry) are refreshed first, only when one is due.
-- IsWarning = 1 when any applicable budget has used its WarnAtPercent. The Spanish/English texts for the reasons are in AIAssistant.Message, chosen by the service.

-- AIAssistant.usp_Access_Resolve and AIAssistant.usp_Access_ResolveAccount, step 44: THE MODEL IS CHOSEN FROM THE MODELS OF THE ACCOUNT (owner decision 2026-12-08). Safe to run more than once. Depends on 011, 026, 041, 042.
-- Scripts 011 and 026 created these procedures; this script re-creates them (CREATE OR ALTER) with every column, every ReasonCode and the whole chain unchanged, so no applied script is edited. What changes is the last step of the chain:
--   Model: the models the account may use with the resolved key are read ONCE from AIAssistant.fn_AccountModel_Allowed(@AccountId, @CredentialId) (script 042: no stored models = every active model of the key's provider;
--   stored models = only those; the key's own model restriction still applies; never a model of another provider). The resolved model is the REQUESTED model when it is in that set, otherwise the account's DEFAULT model
--   (the model staff marked, else the setting DefaultModelCode, else the smallest size, else the lowest Id). An empty set gives ReasonCode 8 (NoModel).
--   usp_Access_Resolve takes the new input @RequestedModelId int = NULL (the model the chat user picked; NULL = the default). usp_Access_ResolveAccount has no such input (a staff test message uses the default).
--   New output columns, appended after ConfigVersion in the first result set of BOTH procedures: AllowedModelCount (how many models the account may use), RequestedModelAllowed (bit: 1 when no model was
--   requested or the requested one is in the set; 0 = the user asked for a model the account may not use: the answer still carries the default model, and THE SERVICE decides: it refuses the message and calls no
--   model), ModelDisplayName and ModelSizeTier of the resolved model. Without a resolved model (a reason other than Ok that stops before the model step) they are 0, 1, NULL and NULL.
-- One round trip as before: the set is a handful of rows read once into a table variable; the plan uses PK_ApiCredential, IX_Model_ProviderId, PK_TenantAiAccountModel and PK_ApiCredentialModel.
-- ---- usp_Access_Resolve (the chain of script 011 with the model step of this script) ----

-- AIAssistant.usp_Access_Resolve and AIAssistant.usp_Access_ResolveAccount, step 49: THE KEY IS RESOLVED PER MODEL, ACROSS ALL THE KEYS OF THE CUSTOMER (owner decision 2026-12-08, see scripts 047 and 048). Safe to run more than once. Depends on 011, 026, 044, 047, 048.
-- Scripts 011, 026 and 044 created these procedures; this script re-creates them (CREATE OR ALTER) so no applied script is edited. Every column of both result sets, the budget and limit checks, the user check, the language
-- and the one-round-trip shape are unchanged. What changes is how the KEY and the MODEL are chosen:
--   * Before: ONE key (KeyMode 1 the PlatformCredentialId, KeyMode 2 the latest active client key, FallbackToPlatform) and the models of that key's provider (fn_AccountModel_Allowed). KeyMode, PlatformCredentialId and
--     FallbackToPlatform are no longer read.
--   * Now: the models the account may use across ALL its usable keys are read ONCE from AIAssistant.fn_AccountModel_AllowedAll(@AccountId) (script 048: active own keys plus active links to platform keys, own key preferred
--     for a provider, the key restriction and the customer's chosen models applied, one default). The resolved model is the REQUESTED one (@RequestedModelId, usp_Access_Resolve only) when it is in the set, else the
--     account's DEFAULT; THE CREDENTIAL AND THE PROVIDER COLUMNS (CredentialId, KeySource, ProviderId, ProviderCode, ProviderKind, BaseUrl) ARE THOSE OF THE KEY OF THE RESOLVED MODEL, so a Gemini model uses the Gemini
--     key and a Grok model the Grok key. The budget checks use that key (a key budget, the account's parish or diocese budget counting that key source; a platform key with no budget is refused).
-- ReasonCode (first failure wins): 0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed (usp_Access_Resolve only), 4 NoKey = the customer has NO key configured (no own key that is Active or Invalid and no active link to a platform key),
--   5 KeyInvalid = it HAS keys but none is usable (Invalid, expired, a platform key that is not Active, an inactive provider), 6 LimitReached, 7 NoBudget, 8 NoModel = it has usable keys but no allowed active model.
--   The columns added by script 044 (AllowedModelCount, RequestedModelAllowed, ModelDisplayName, ModelSizeTier) keep their meaning: they describe the whole set and the resolved model.
-- Indexes used: IX_ApiCredential_AccountId, PK_TenantAiAccountKey, PK_ApiCredential, PK_Provider, IX_Model_ProviderId, PK_ApiCredentialModel, PK_TenantAiAccountModel, UX_TokenBudget_Scope.
-- ---- usp_Access_Resolve ----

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

-- ======================================================================================================================================================
-- usp_Access_ResolveAccount
-- ======================================================================================================================================================

-- AIAssistant.usp_Access_ResolveAccount, step 26: the access chain of usp_Access_Resolve (script 011) for ONE ACCOUNT, with no signed-in user. Safe to run more than once.
-- Used by the "Send Test Message" action of the AI Customers page (design section 17, point 5): Acutis staff are not members of any diocese or parish, so the user check of
-- usp_Access_Resolve cannot apply to them. The procedure answers the same two result sets as 011 (one row, then the budgets) so the service reads both with the same code.
-- Single-purpose procedure (AIAssistant.usp_{Feature}_{Purpose}), no ActionId. Depends on 003, 004, 005, 007 to 011.
-- The chain, first failure wins (ReasonCode): 0 Ok, 1 NoAccount, 2 Disabled, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 NoBudget, 8 NoModel (3 UserNotAllowed never happens here).
--   Account: the account row of @AccountId itself (an enabled flag of 0 gives Disabled).
--   Key, model and budgets: exactly as script 011 (KeyMode 1 platform key, KeyMode 2 active client key, FallbackToPlatform, the default model of the key's provider, the key / parish /
--   diocese budgets that count the key source, a platform key needs a budget, a hard-stop budget below MinReserveTokens blocks).
-- Budgets that are due (monthly reset, prepaid expiry) are refreshed first, only when one is due.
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

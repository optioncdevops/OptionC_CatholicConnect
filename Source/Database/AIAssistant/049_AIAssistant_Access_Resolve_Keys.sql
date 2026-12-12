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

    IF @ParishId IS NOT NULL
        SELECT TOP (1) @AccountId = Id FROM AIAssistant.TenantAiAccount WHERE TenantType = 2 AND ParishId = @ParishId;
    IF @AccountId IS NULL
        SELECT TOP (1) @AccountId = Id FROM AIAssistant.TenantAiAccount
        WHERE TenantType = 1 AND DioceseId = @DioceseId AND (@ParishId IS NULL OR ApplyToChildParishes = 1);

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
        DECLARE @EffParishId int = ISNULL(@ParishId, @AccParishId);
        INSERT INTO @Budget (BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent)
        SELECT b.Id, b.ScopeType, b.ScopeId, b.BalanceTokens, b.PeriodGrantedTokens, b.WarnAtPercent, b.HardStop,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END
        FROM AIAssistant.TokenBudget AS b
        WHERE b.IsActive = 1
          AND ((b.ScopeType = 1 AND b.ScopeId = @CredentialId)
            OR (b.ScopeType = 2 AND b.ScopeId = @EffParishId AND (b.CountsKeySource = 3 OR b.CountsKeySource = @Source))
            OR (b.ScopeType = 3 AND b.ScopeId = @DioceseId AND (b.CountsKeySource = 3 OR b.CountsKeySource = @Source)));

        IF @Source = 1 AND NOT EXISTS (SELECT 1 FROM @Budget) SET @Reason = 7;
        ELSE IF EXISTS (SELECT 1 FROM @Budget WHERE HardStop = 1 AND BalanceTokens < @MinReserve) SET @Reason = 6;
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
        WHERE b.IsActive = 1
          AND ((b.ScopeType = 1 AND b.ScopeId = @CredentialId)
            OR (b.ScopeType = 2 AND b.ScopeId = @AccParishId AND (b.CountsKeySource = 3 OR b.CountsKeySource = @Source))
            OR (b.ScopeType = 3 AND b.ScopeId = @AccDioceseId AND (b.CountsKeySource = 3 OR b.CountsKeySource = @Source)));

        IF @Source = 1 AND NOT EXISTS (SELECT 1 FROM @Budget) SET @Reason = 7;
        ELSE IF EXISTS (SELECT 1 FROM @Budget WHERE HardStop = 1 AND BalanceTokens < @MinReserve) SET @Reason = 6;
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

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

    DECLARE @TenantType tinyint, @AccDioceseId int, @AccParishId int, @IsEnabled bit, @KeyMode tinyint, @PlatformCredentialId int, @Fallback bit, @AllowAll bit,
            @DefaultLanguage nvarchar(10), @AssistantName nvarchar(100), @Greeting nvarchar(500), @Tone nvarchar(50), @SupportEn nvarchar(500), @SupportEs nvarchar(500);
    DECLARE @UserLanguage nvarchar(10), @CredentialId int, @Source tinyint, @ProviderId int, @ProviderCode nvarchar(50), @ProviderKind tinyint, @BaseUrl nvarchar(500);
    DECLARE @ModelId int, @ModelCode nvarchar(100), @IsWarning bit = 0, @AnyClientKey bit = 0;
    DECLARE @AllowedModelCount int = 0, @RequestedModelAllowed bit = 1, @ModelDisplayName nvarchar(100), @ModelSizeTier tinyint;
    DECLARE @Allowed TABLE (ModelId int NOT NULL PRIMARY KEY, ModelCode nvarchar(100) NOT NULL, DisplayName nvarchar(100) NOT NULL, SizeTier tinyint NULL, IsDefault bit NOT NULL);

    IF @AccountId IS NULL
        SET @Reason = 1;
    ELSE
    BEGIN
        SELECT @TenantType = TenantType, @AccDioceseId = DioceseId, @AccParishId = ParishId, @IsEnabled = IsEnabled, @KeyMode = KeyMode,
               @PlatformCredentialId = PlatformCredentialId, @Fallback = FallbackToPlatform, @AllowAll = AllowAllUsers, @DefaultLanguage = DefaultLanguage,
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
            IF @KeyMode = 2
            BEGIN
                SELECT TOP (1) @CredentialId = k.Id FROM AIAssistant.ApiCredential AS k
                WHERE k.AccountId = @AccountId AND k.Source = 2 AND k.Status = 1 AND (k.ExpiresOn IS NULL OR k.ExpiresOn > @Now) ORDER BY k.Id DESC;
                SELECT @AnyClientKey = 1 WHERE EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE AccountId = @AccountId AND Source = 2 AND Status IN (1, 2));
            END;

            IF @CredentialId IS NULL AND (@KeyMode = 1 OR @Fallback = 1)
                SELECT @CredentialId = k.Id FROM AIAssistant.ApiCredential AS k
                WHERE k.Id = @PlatformCredentialId AND k.Source = 1 AND k.AccountId IS NULL AND k.Status = 1 AND (k.ExpiresOn IS NULL OR k.ExpiresOn > @Now);

            IF @CredentialId IS NULL
                SET @Reason = CASE WHEN @AnyClientKey = 1 OR ((@KeyMode = 1 OR @Fallback = 1) AND EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Id = @PlatformCredentialId AND Source = 1 AND AccountId IS NULL)) THEN 5 ELSE 4 END;
        END;

        IF @Reason = 0
        BEGIN
            SELECT @Source = k.Source, @ProviderId = k.ProviderId, @ProviderCode = p.Code, @ProviderKind = p.Kind, @BaseUrl = ISNULL(k.BaseUrl, p.BaseUrl)
            FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId AND p.IsActive = 1 WHERE k.Id = @CredentialId;

            -- the models this account may use with this key (AIAssistant.fn_AccountModel_Allowed, script 042); a requested model that is in the set is the one used, otherwise the account default
            IF @ProviderId IS NOT NULL
            BEGIN
                INSERT INTO @Allowed (ModelId, ModelCode, DisplayName, SizeTier, IsDefault)
                SELECT a.ModelId, a.ModelCode, a.DisplayName, a.SizeTier, a.IsDefault FROM AIAssistant.fn_AccountModel_Allowed(@AccountId, @CredentialId) AS a;
                SELECT @AllowedModelCount = COUNT(1) FROM @Allowed;
                IF @RequestedModelId IS NOT NULL
                    SET @RequestedModelAllowed = CASE WHEN EXISTS (SELECT 1 FROM @Allowed WHERE ModelId = @RequestedModelId) THEN 1 ELSE 0 END;
                SELECT TOP (1) @ModelId = a.ModelId, @ModelCode = a.ModelCode, @ModelDisplayName = a.DisplayName, @ModelSizeTier = a.SizeTier
                FROM @Allowed AS a
                ORDER BY CASE WHEN a.ModelId = @RequestedModelId THEN 0 ELSE 1 END, CASE WHEN a.IsDefault = 1 THEN 0 ELSE 1 END, a.ModelId;
            END;

            IF @ProviderId IS NULL OR @ModelId IS NULL SET @Reason = 8;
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

-- ---- usp_Access_ResolveAccount (the chain of script 026 with the model step of this script) ----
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

    DECLARE @TenantType tinyint, @AccDioceseId int, @AccParishId int, @IsEnabled bit, @KeyMode tinyint, @PlatformCredentialId int, @Fallback bit,
            @DefaultLanguage nvarchar(10), @AssistantName nvarchar(100), @Greeting nvarchar(500), @Tone nvarchar(50), @SupportEn nvarchar(500), @SupportEs nvarchar(500);
    DECLARE @CredentialId int, @Source tinyint, @ProviderId int, @ProviderCode nvarchar(50), @ProviderKind tinyint, @BaseUrl nvarchar(500);
    DECLARE @ModelId int, @ModelCode nvarchar(100), @IsWarning bit = 0, @AnyClientKey bit = 0;
    DECLARE @AllowedModelCount int = 0, @RequestedModelAllowed bit = 1, @ModelDisplayName nvarchar(100), @ModelSizeTier tinyint;
    DECLARE @Allowed TABLE (ModelId int NOT NULL PRIMARY KEY, ModelCode nvarchar(100) NOT NULL, DisplayName nvarchar(100) NOT NULL, SizeTier tinyint NULL, IsDefault bit NOT NULL);
    DECLARE @RequestedModelId int = NULL;   -- the staff test message never asks for a model: the account default is used

    IF @FoundAccountId IS NULL
        SET @Reason = 1;
    ELSE
    BEGIN
        SELECT @TenantType = TenantType, @AccDioceseId = DioceseId, @AccParishId = ParishId, @IsEnabled = IsEnabled, @KeyMode = KeyMode,
               @PlatformCredentialId = PlatformCredentialId, @Fallback = FallbackToPlatform, @DefaultLanguage = DefaultLanguage,
               @AssistantName = AssistantName, @Greeting = Greeting, @Tone = Tone, @SupportEn = SupportContactTextEn, @SupportEs = SupportContactTextEs
        FROM AIAssistant.TenantAiAccount WHERE Id = @AccountId;

        IF @IsEnabled = 0
            SET @Reason = 2;

        IF @Reason = 0
        BEGIN
            IF @KeyMode = 2
            BEGIN
                SELECT TOP (1) @CredentialId = k.Id FROM AIAssistant.ApiCredential AS k
                WHERE k.AccountId = @AccountId AND k.Source = 2 AND k.Status = 1 AND (k.ExpiresOn IS NULL OR k.ExpiresOn > @Now) ORDER BY k.Id DESC;
                SELECT @AnyClientKey = 1 WHERE EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE AccountId = @AccountId AND Source = 2 AND Status IN (1, 2));
            END;

            IF @CredentialId IS NULL AND (@KeyMode = 1 OR @Fallback = 1)
                SELECT @CredentialId = k.Id FROM AIAssistant.ApiCredential AS k
                WHERE k.Id = @PlatformCredentialId AND k.Source = 1 AND k.AccountId IS NULL AND k.Status = 1 AND (k.ExpiresOn IS NULL OR k.ExpiresOn > @Now);

            IF @CredentialId IS NULL
                SET @Reason = CASE WHEN @AnyClientKey = 1 OR ((@KeyMode = 1 OR @Fallback = 1) AND EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Id = @PlatformCredentialId AND Source = 1 AND AccountId IS NULL)) THEN 5 ELSE 4 END;
        END;

        IF @Reason = 0
        BEGIN
            SELECT @Source = k.Source, @ProviderId = k.ProviderId, @ProviderCode = p.Code, @ProviderKind = p.Kind, @BaseUrl = ISNULL(k.BaseUrl, p.BaseUrl)
            FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.Provider AS p ON p.Id = k.ProviderId AND p.IsActive = 1 WHERE k.Id = @CredentialId;

            -- the models this account may use with this key (AIAssistant.fn_AccountModel_Allowed, script 042); a requested model that is in the set is the one used, otherwise the account default
            IF @ProviderId IS NOT NULL
            BEGIN
                INSERT INTO @Allowed (ModelId, ModelCode, DisplayName, SizeTier, IsDefault)
                SELECT a.ModelId, a.ModelCode, a.DisplayName, a.SizeTier, a.IsDefault FROM AIAssistant.fn_AccountModel_Allowed(@AccountId, @CredentialId) AS a;
                SELECT @AllowedModelCount = COUNT(1) FROM @Allowed;
                IF @RequestedModelId IS NOT NULL
                    SET @RequestedModelAllowed = CASE WHEN EXISTS (SELECT 1 FROM @Allowed WHERE ModelId = @RequestedModelId) THEN 1 ELSE 0 END;
                SELECT TOP (1) @ModelId = a.ModelId, @ModelCode = a.ModelCode, @ModelDisplayName = a.DisplayName, @ModelSizeTier = a.SizeTier
                FROM @Allowed AS a
                ORDER BY CASE WHEN a.ModelId = @RequestedModelId THEN 0 ELSE 1 END, CASE WHEN a.IsDefault = 1 THEN 0 ELSE 1 END, a.ModelId;
            END;

            IF @ProviderId IS NULL OR @ModelId IS NULL SET @Reason = 8;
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

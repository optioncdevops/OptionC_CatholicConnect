-- AIAssistant.usp_Access_ResolveAccount, step 26: the access chain of usp_Access_Resolve (script 011) for ONE ACCOUNT, with no signed-in user. Safe to run more than once.
-- Used by the "Send Test Message" action of the AI Customers page (design section 17, point 5): Acutis staff are not members of any diocese or parish, so the user check of
-- usp_Access_Resolve cannot apply to them. The procedure answers the same two result sets as 011 (one row, then the budgets) so the service reads both with the same code.
-- Single-purpose procedure (AIAssistant.usp_{Feature}_{Purpose}), no ActionId. Depends on 003, 004, 005, 007 to 011.
-- The chain, first failure wins (ReasonCode): 0 Ok, 1 NoAccount, 2 Disabled, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 NoBudget, 8 NoModel (3 UserNotAllowed never happens here).
--   Account: the account row of @AccountId itself (an enabled flag of 0 gives Disabled).
--   Key, model and budgets: exactly as script 011 (KeyMode 1 platform key, KeyMode 2 active client key, FallbackToPlatform, the default model of the key's provider, the key / parish /
--   diocese budgets that count the key source, a platform key needs a budget, a hard-stop budget below MinReserveTokens blocks).
-- Budgets that are due (monthly reset, prepaid expiry) are refreshed first, only when one is due.
CREATE OR ALTER PROCEDURE AIAssistant.usp_Access_ResolveAccount
    @AccountId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2 = SYSUTCDATETIME();
    DECLARE @MinReserve bigint = ISNULL((SELECT TRY_CAST(SettingValue AS bigint) FROM AIAssistant.Setting WHERE SettingKey = N'MinReserveTokens'), 2000);
    DECLARE @DefaultModelCode nvarchar(100) = (SELECT SettingValue FROM AIAssistant.Setting WHERE SettingKey = N'DefaultModelCode');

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

            SELECT TOP (1) @ModelId = m.Id, @ModelCode = m.ModelCode
            FROM AIAssistant.Model AS m
            WHERE m.ProviderId = @ProviderId AND m.IsActive = 1
              AND (NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = @CredentialId)
                   OR EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = @CredentialId AND cm.ModelId = m.Id))
            ORDER BY CASE WHEN m.ModelCode = @DefaultModelCode THEN 0 ELSE 1 END, m.Id;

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
           @ModelId AS ModelId, @ModelCode AS ModelCode, @IsWarning AS IsWarning, (SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1) AS ConfigVersion;

    SELECT BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent FROM @Budget ORDER BY ScopeType, BudgetId;
END
GO

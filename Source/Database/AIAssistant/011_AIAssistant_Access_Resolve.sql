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
CREATE OR ALTER PROCEDURE AIAssistant.usp_Access_Resolve
    @DioceseId int,
    @ParishId  int = NULL,
    @UserId    int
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
           @ModelId AS ModelId, @ModelCode AS ModelCode, @IsWarning AS IsWarning, (SELECT VersionNumber FROM AIAssistant.ConfigVersion WHERE Id = 1) AS ConfigVersion;

    SELECT BudgetId, ScopeType, ScopeId, BalanceTokens, PeriodGrantedTokens, WarnAtPercent, HardStop, UsedPercent FROM @Budget ORDER BY ScopeType, BudgetId;
END
GO

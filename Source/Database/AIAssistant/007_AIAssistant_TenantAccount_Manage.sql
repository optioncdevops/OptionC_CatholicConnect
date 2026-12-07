-- AIAssistant.usp_TenantAccount_Manage: the "AI Customers" page of ParishAcutis (a diocese or parish with the AI Integration module). Safe to run more than once.
-- Depends on 003 (tenant tables), 004 (credentials), 005 (budgets). The key, the limits and the users are saved by their own procedures.
-- @ActionId, in ascending order with no gaps: 1 = insert an account (DefaultNumber.One), 2 = update an account (Two),
--   3 = RESERVED (Three; accounts are disabled with IsEnabled = 0, never deleted, because their history is kept: the action ends in THROW),
--   4 = get one account (Four): five result sets: account, latest consent, keys (no key value), budgets, allowed-user count,
--   5 = get the list (Five): one page, then the total count, 6 = exists check (Six): one row with the id of the account of that diocese or parish, if any.
-- Insert: id -1 = the diocese (or the parish, for a parish account) does not exist or is deleted; a parish account always takes its diocese from dbo.Parish; id -2 = the chosen
-- platform key is not a platform key; id -3 = the diocese or parish already has an account (checked in the transaction). Update: RowsAffected -1 = the chosen platform key is not a platform key.
-- Insert and update write the history row (TenantAiAccountEvent) and the before/after audit row (ConfigAuditLog) and bump ConfigVersion, in one transaction.
-- A non-empty @DataPolicyVersion also adds a consent row.
-- List status (derived, from the account's own budget only; the full check is AIAssistant.usp_Access_Resolve): 1 Active, 2 Warning (used percent at or above the warn
-- percent), 3 Blocked (balance below the reserve or no balance), 4 Disabled.
-- Indexes used by the list: UX_TenantAiAccount_Diocese / UX_TenantAiAccount_Parish, UX_TokenBudget_Scope. The list is bounded by the number of dioceses and parishes
-- that have an account; paging is done in SQL.
CREATE OR ALTER PROCEDURE AIAssistant.usp_TenantAccount_Manage
    @ActionId             int,
    @Id                   int            = NULL,
    @TenantType           tinyint        = NULL,
    @DioceseId            int            = NULL,
    @ParishId             int            = NULL,
    @IsEnabled            bit            = NULL,
    @ApplyToChildParishes bit            = NULL,
    @DefaultLanguage      nvarchar(10)   = NULL,
    @AssistantName        nvarchar(100)  = NULL,
    @Greeting             nvarchar(500)  = NULL,
    @Tone                 nvarchar(50)   = NULL,
    @SupportContactTextEn nvarchar(500)  = NULL,
    @SupportContactTextEs nvarchar(500)  = NULL,
    @KeyMode              tinyint        = NULL,
    @PlatformCredentialId int            = NULL,
    @FallbackToPlatform   bit            = NULL,
    @AllowAllUsers        bit            = NULL,
    @DataPolicyVersion    nvarchar(50)   = NULL,
    @ConsentProviderId    int            = NULL,
    @AcceptedByName       nvarchar(200)  = NULL,
    @AcceptedOn           date           = NULL,
    @ConsentReference     nvarchar(200)  = NULL,
    @StatusFilter         tinyint        = NULL,
    @CreatedBy            int            = NULL,
    @UpdatedBy            int            = NULL,
    @PageNumber           int            = 1,
    @PageSize             int            = 10,
    @Search               nvarchar(100)  = NULL,
    @SortBy               nvarchar(50)   = NULL,
    @SortDescending       bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MinReserve bigint = ISNULL((SELECT TRY_CAST(SettingValue AS bigint) FROM AIAssistant.Setting WHERE SettingKey = N'MinReserveTokens'), 2000);
    DECLARE @Before nvarchar(max), @After nvarchar(max), @NewId int;

    IF @ActionId = 1        -- insert
    BEGIN
        -- A parish account takes its diocese from the parish itself (the client never sends a diocese that could disagree). Id = -1 when the diocese or parish does not exist or is deleted.
        IF @TenantType = 2 SET @DioceseId = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
        IF @TenantType = 1 SET @ParishId = NULL;
        IF NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(-1 AS int) AS Id;
            RETURN;
        END;

        -- Only a platform key (Source 1, shared catalogue row, no owner) may be chosen here: a client key belongs to its own account. Id = -2 when it is not one.
        IF @PlatformCredentialId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Id = @PlatformCredentialId AND Source = 1 AND AccountId IS NULL)
        BEGIN
            SELECT CAST(-2 AS int) AS Id;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One account per diocese or parish, checked inside the transaction under a lock so two concurrent adds cannot both pass (the unique indexes stay the backstop). Id = -3.
            IF EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WITH (UPDLOCK, HOLDLOCK) WHERE (@TenantType = 1 AND TenantType = 1 AND DioceseId = @DioceseId) OR (@TenantType = 2 AND TenantType = 2 AND ParishId = @ParishId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CAST(-3 AS int) AS Id;
                RETURN;
            END;

            INSERT INTO AIAssistant.TenantAiAccount
                (TenantType, DioceseId, ParishId, IsEnabled, ApplyToChildParishes, DefaultLanguage, AssistantName, Greeting, Tone, SupportContactTextEn, SupportContactTextEs,
                 KeyMode, PlatformCredentialId, FallbackToPlatform, AllowAllUsers, CreatedBy)
            VALUES
                (@TenantType, @DioceseId, @ParishId, ISNULL(@IsEnabled, 0), ISNULL(@ApplyToChildParishes, 0), ISNULL(@DefaultLanguage, N'auto'), @AssistantName, @Greeting, @Tone,
                 @SupportContactTextEn, @SupportContactTextEs, ISNULL(@KeyMode, 1), @PlatformCredentialId, ISNULL(@FallbackToPlatform, 0), ISNULL(@AllowAllUsers, 0), @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            SELECT @After = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Created', N'Account added.', @CreatedBy);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TenantAiAccount', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);

            IF @DataPolicyVersion IS NOT NULL AND @AcceptedByName IS NOT NULL AND @AcceptedOn IS NOT NULL
                INSERT INTO AIAssistant.TenantConsent (AccountId, DataPolicyVersion, ProviderId, AcceptedByName, AcceptedOn, Reference, EnteredBy)
                VALUES (@NewId, @DataPolicyVersion, @ConsentProviderId, @AcceptedByName, @AcceptedOn, @ConsentReference, @CreatedBy);

            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT @NewId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        -- RowsAffected = -1 when the chosen platform key is not a platform key (a client key of another account can never be pointed at).
        IF @PlatformCredentialId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredential WHERE Id = @PlatformCredentialId AND Source = 1 AND AccountId IS NULL)
        BEGIN
            SELECT CAST(-1 AS int) AS RowsAffected;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Before = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.TenantAiAccount
            SET IsEnabled            = ISNULL(@IsEnabled, IsEnabled),
                ApplyToChildParishes = CASE WHEN TenantType = 1 THEN ISNULL(@ApplyToChildParishes, ApplyToChildParishes) ELSE 0 END,
                DefaultLanguage      = ISNULL(@DefaultLanguage, DefaultLanguage),
                AssistantName        = @AssistantName,
                Greeting             = @Greeting,
                Tone                 = @Tone,
                SupportContactTextEn = @SupportContactTextEn,
                SupportContactTextEs = @SupportContactTextEs,
                KeyMode              = ISNULL(@KeyMode, KeyMode),
                PlatformCredentialId = @PlatformCredentialId,
                FallbackToPlatform   = ISNULL(@FallbackToPlatform, FallbackToPlatform),
                AllowAllUsers        = ISNULL(@AllowAllUsers, AllowAllUsers),
                UpdatedBy            = @UpdatedBy,
                UpdatedAt            = SYSUTCDATETIME()
            WHERE Id = @Id;

            DECLARE @Rows int = @@ROWCOUNT;
            IF @Rows > 0
            BEGIN
                SELECT @After = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy) VALUES (@Id, N'Updated', N'Account settings changed.', @UpdatedBy);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'TenantAiAccount', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);

                IF @DataPolicyVersion IS NOT NULL AND @AcceptedByName IS NOT NULL AND @AcceptedOn IS NOT NULL
                    INSERT INTO AIAssistant.TenantConsent (AccountId, DataPolicyVersion, ProviderId, AcceptedByName, AcceptedOn, Reference, EnteredBy)
                    VALUES (@Id, @DataPolicyVersion, @ConsentProviderId, @AcceptedByName, @AcceptedOn, @ConsentReference, @UpdatedBy);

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
    ELSE IF @ActionId = 3   -- reserved: accounts are disabled, never deleted
        THROW 50003, 'Accounts are disabled with IsEnabled = 0 and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one account
    BEGIN
        SELECT a.Id, a.TenantType, a.DioceseId, d.Name AS DioceseName, a.ParishId, p.Name AS ParishName, ISNULL(p.Name, d.Name) AS TenantName,
               a.IsEnabled, a.ApplyToChildParishes, a.DefaultLanguage, a.AssistantName, a.Greeting, a.Tone, a.SupportContactTextEn, a.SupportContactTextEs,
               a.KeyMode, a.PlatformCredentialId, a.FallbackToPlatform, a.AllowAllUsers, a.CreatedAt, a.UpdatedAt
        FROM AIAssistant.TenantAiAccount AS a
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        WHERE a.Id = @Id;

        SELECT TOP (1) c.Id, c.DataPolicyVersion, c.ProviderId, pr.Name AS ProviderName, c.AcceptedByName, c.AcceptedOn, c.Reference
        FROM AIAssistant.TenantConsent AS c
        LEFT JOIN AIAssistant.Provider AS pr ON pr.Id = c.ProviderId
        WHERE c.AccountId = @Id
        ORDER BY c.Id DESC;

        SELECT k.Id, k.ProviderId, pr.Name AS ProviderName, k.Source, k.Label, k.Last4, k.BaseUrl, k.Status, k.LastValidatedOn, k.ExpiresOn
        FROM AIAssistant.ApiCredential AS k
        INNER JOIN AIAssistant.Provider AS pr ON pr.Id = k.ProviderId
        WHERE k.AccountId = @Id
           OR k.Id = (SELECT PlatformCredentialId FROM AIAssistant.TenantAiAccount WHERE Id = @Id)
        ORDER BY k.Id DESC;

        SELECT b.Id, b.ScopeType, b.ScopeId, b.CountsKeySource, b.PeriodType, b.MonthlyAllowance, b.WarnAtPercent, b.HardStop, b.IsActive, b.BalanceTokens,
               b.PeriodGrantedTokens, b.ExpiresOn, b.NextResetOn,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent
        FROM AIAssistant.TokenBudget AS b
        INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = @Id
        WHERE (b.ScopeType = 3 AND a.TenantType = 1 AND b.ScopeId = a.DioceseId)
           OR (b.ScopeType = 2 AND a.TenantType = 2 AND b.ScopeId = a.ParishId)
           OR (b.ScopeType = 1 AND b.ScopeId IN (SELECT k.Id FROM AIAssistant.ApiCredential AS k WHERE k.AccountId = a.Id OR k.Id = a.PlatformCredentialId));

        SELECT COUNT(1) AS AllowedUserCount FROM AIAssistant.TenantAiUserAccess WHERE AccountId = @Id AND IsAllowed = 1;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        ;WITH Matched AS
        (
            SELECT a.Id, a.TenantType, a.DioceseId, d.Name AS DioceseName, a.ParishId, p.Name AS ParishName, ISNULL(p.Name, d.Name) AS TenantName,
                   a.IsEnabled, a.ApplyToChildParishes, a.KeyMode, a.AllowAllUsers, a.UpdatedAt, a.CreatedAt,
                   b.BalanceTokens, b.PeriodGrantedTokens, b.WarnAtPercent,
                   CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent,
                   CAST(CASE WHEN a.IsEnabled = 0 THEN 4
                             WHEN b.Id IS NULL OR b.BalanceTokens < @MinReserve THEN 3
                             WHEN b.PeriodGrantedTokens > 0 AND (b.PeriodGrantedTokens - b.BalanceTokens) * 100 >= CAST(b.WarnAtPercent AS bigint) * b.PeriodGrantedTokens THEN 2
                             ELSE 1 END AS tinyint) AS Status
            FROM AIAssistant.TenantAiAccount AS a
            INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
            LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
            LEFT JOIN AIAssistant.TokenBudget AS b ON b.IsActive = 1 AND ((b.ScopeType = 3 AND a.TenantType = 1 AND b.ScopeId = a.DioceseId) OR (b.ScopeType = 2 AND a.TenantType = 2 AND b.ScopeId = a.ParishId))
            WHERE (@TenantType IS NULL OR a.TenantType = @TenantType)
              AND (@DioceseId IS NULL OR a.DioceseId = @DioceseId)
              AND (@IsEnabled IS NULL OR a.IsEnabled = @IsEnabled)
              AND (@Search IS NULL OR ISNULL(p.Name, d.Name) LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
        )
        SELECT m.Id, m.TenantType, m.DioceseId, m.DioceseName, m.ParishId, m.ParishName, m.TenantName, m.IsEnabled, m.ApplyToChildParishes, m.KeyMode,
               m.BalanceTokens, m.PeriodGrantedTokens, m.UsedPercent, m.Status, m.UpdatedAt,
               (SELECT COUNT(1) FROM AIAssistant.TenantAiUserAccess AS u WHERE u.AccountId = m.Id AND u.IsAllowed = 1) AS AllowedUserCount,
               (SELECT TOP (1) pr.Name FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.Provider AS pr ON pr.Id = k.ProviderId
                WHERE k.AccountId = m.Id AND k.Status = 1 ORDER BY k.Id DESC) AS ClientProviderName
        FROM Matched AS m
        WHERE @StatusFilter IS NULL OR m.Status = @StatusFilter
        ORDER BY CASE WHEN @SortBy = N'TenantName' AND @SortDescending = 1 THEN m.TenantName END DESC,
                 CASE WHEN ISNULL(@SortBy, N'TenantName') = N'TenantName' AND @SortDescending = 0 THEN m.TenantName END ASC,
                 CASE WHEN @SortBy = N'BalanceTokens' AND @SortDescending = 1 THEN m.BalanceTokens END DESC,
                 CASE WHEN @SortBy = N'BalanceTokens' AND @SortDescending = 0 THEN m.BalanceTokens END ASC,
                 CASE WHEN @SortBy = N'UpdatedAt' AND @SortDescending = 1 THEN m.UpdatedAt END DESC,
                 CASE WHEN @SortBy = N'UpdatedAt' AND @SortDescending = 0 THEN m.UpdatedAt END ASC,
                 m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        ;WITH Matched AS
        (
            SELECT a.Id,
                   CAST(CASE WHEN a.IsEnabled = 0 THEN 4
                             WHEN b.Id IS NULL OR b.BalanceTokens < @MinReserve THEN 3
                             WHEN b.PeriodGrantedTokens > 0 AND (b.PeriodGrantedTokens - b.BalanceTokens) * 100 >= CAST(b.WarnAtPercent AS bigint) * b.PeriodGrantedTokens THEN 2
                             ELSE 1 END AS tinyint) AS Status
            FROM AIAssistant.TenantAiAccount AS a
            INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
            LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
            LEFT JOIN AIAssistant.TokenBudget AS b ON b.IsActive = 1 AND ((b.ScopeType = 3 AND a.TenantType = 1 AND b.ScopeId = a.DioceseId) OR (b.ScopeType = 2 AND a.TenantType = 2 AND b.ScopeId = a.ParishId))
            WHERE (@TenantType IS NULL OR a.TenantType = @TenantType)
              AND (@DioceseId IS NULL OR a.DioceseId = @DioceseId)
              AND (@IsEnabled IS NULL OR a.IsEnabled = @IsEnabled)
              AND (@Search IS NULL OR ISNULL(p.Name, d.Name) LIKE @Search + N'%' OR d.Name LIKE @Search + N'%')
        )
        SELECT COUNT(1) AS TotalCount FROM Matched AS m WHERE @StatusFilter IS NULL OR m.Status = @StatusFilter
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- exists check
        SELECT TOP (1) Id FROM AIAssistant.TenantAiAccount
        WHERE (@TenantType = 1 AND TenantType = 1 AND DioceseId = @DioceseId) OR (@TenantType = 2 AND TenantType = 2 AND ParishId = @ParishId);
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

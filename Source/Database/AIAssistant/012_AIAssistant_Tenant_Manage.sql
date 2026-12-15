-- AIAssistant script 012: the procedures of the AI Customers page (accounts, their keys and models, the allowed users).
-- usp_TenantAccount_Manage, usp_TenantUser_Manage.
-- Depends on: 003, 004, 010.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_TenantAccount_Manage
-- ======================================================================================================================================================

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

-- AIAssistant.usp_TenantAccount_Manage, step 43: THE MODELS OF A CUSTOMER (owner decision 2026-12-08). Safe to run more than once. Depends on 003, 004, 005, 007, 041, 042.
-- Script 007 created this procedure; this script re-creates it (CREATE OR ALTER) with every ActionId of 007 unchanged except as noted, so no applied script is edited. NEW parameters: @ModelIds, @DefaultModelId.
-- @ActionId, in ascending order with no gaps: 1 = insert an account (DefaultNumber.One), 2 = update an account (Two),
--   3 = RESERVED (Three; accounts are disabled with IsEnabled = 0, never deleted, because their history is kept: the action ends in THROW),
--   4 = get one account (Four): SIX result sets: account, latest consent, keys (no key value), budgets, allowed-user count, and (NEW) the account's stored models,
--   5 = get the list (Five): one page, then the total count, 6 = exists check (Six): one row with the id of the account of that diocese or parish, if any.
-- Insert: id -1 = the diocese (or the parish, for a parish account) does not exist or is deleted; a parish account always takes its diocese from dbo.Parish; id -2 = the chosen
-- platform key is not a platform key; id -3 = the diocese or parish already has an account (checked in the transaction); NEW id -4 = a chosen model does not exist or is not active, id -5 = a chosen model is
-- not a model of the provider of the account's key, id -6 = the default model is not one of the chosen models (or models were not chosen).
-- Update: RowsAffected -1 = the chosen platform key is not a platform key; NEW -2 = a chosen model does not exist or is not active, -3 = a chosen model is not a model of the provider of the account's key,
-- -4 = the default model is not one of the chosen models.
-- MODELS (new): @ModelIds is a comma separated list of AIAssistant.Model ids. NULL = leave the account's models as they are (an old caller that does not send it changes nothing); an EMPTY text = "all" (every
-- active model of the key's provider, the owner's default: the stored rows are removed); ids = exactly those models (the stored rows are replaced). @DefaultModelId marks the account's default model and must be
-- one of @ModelIds (NULL = none marked: the rule of AIAssistant.fn_AccountModel_Allowed picks). The key's provider is every provider the account has a key for (an active or invalid client key, and the platform
-- key being saved); when the account has no key yet the provider check is skipped (the models are checked against the key when it is added and a model of another provider simply does not match). The models
-- are saved in the SAME transaction as the account; a change writes a TenantAiAccountEvent row ('Models changed') and a ConfigAuditLog row (TableName TenantAiAccountModel) with the before/after ids.
-- Insert and update write the history row (TenantAiAccountEvent) and the before/after audit row (ConfigAuditLog) and bump ConfigVersion, in one transaction.
-- A non-empty @DataPolicyVersion also adds a consent row.
-- List status (derived, from the account's own budget only; the full check is AIAssistant.usp_Access_Resolve): 1 Active, 2 Warning (used percent at or above the warn
-- percent), 3 Blocked (balance below the reserve or no balance), 4 Disabled.
-- Indexes used by the list: UX_TenantAiAccount_Diocese / UX_TenantAiAccount_Parish, UX_TokenBudget_Scope. The list is bounded by the number of dioceses and parishes
-- that have an account; paging is done in SQL. The models read uses PK_TenantAiAccountModel and IX_ApiCredential_AccountId.

-- AIAssistant.usp_TenantAccount_Manage, step 51: MANY KEYS PER CUSTOMER, THE STATUS REASON (owner decision 2026-12-08, see scripts 047 to 050). Safe to run more than once. Depends on 003, 004, 005, 043, 047, 048.
-- Script 007 created this procedure and script 043 re-created it; this script re-creates it (CREATE OR ALTER) so no applied script is edited. NEW parameters: @CredentialId and @IsActive (the platform-key link actions).
-- NEW function AIAssistant.fn_AccountKey_List(@AccountId): the keys of one customer, one row per key: KeyId, Source (2 own client key, 1 linked platform key), ProviderId, ProviderName, ProviderKind, Label, Last4, Status (the credential
--   status 1 Active, 2 Invalid, 3 Disabled), IsLinkActive (bit: 1 for an own key, TenantAiAccountKey.IsActive for a platform key), ExpiresOn, LastValidatedOn, CreatedAt, ModelCount (rows of the key's own restriction ApiCredentialModel;
--   0 = every model of the provider), UsedForProvider (bit: this key is the one used for its provider, own key before platform key, script 048). No key value, cipher text, master key id or settings name is ever part of it.
--
-- @ActionId, in ascending order with no gaps: 1 = insert an account (DefaultNumber.One), 2 = update an account (Two),
--   3 = RESERVED (Three; accounts are disabled with IsEnabled = 0, never deleted, because their history is kept: the action ends in THROW),
--   4 = get one account (Four): SIX result sets: the account (with Status and StatusReason, NEW), the latest consent, the KEYS (CHANGED: the rows of fn_AccountKey_List, own keys and linked platform keys), the budgets (a key budget of an own or
--       a linked key shows), the allowed-user count, the account's stored models (IsStale = the account has a usable key and the model is of a provider it has no usable key for),
--   5 = get the list (Five): one page, then the total count: the list now returns StatusReason (NEW),
--   6 = exists check (Six): one row with the id of the account of that diocese or parish, if any,
--   7 = NEW (Seven): the keys of one account: the rows of fn_AccountKey_List ordered by provider name, then own keys before platform keys, then newest first. Bounded (a customer holds a handful of keys, history included), so it is not paged.
--   8 = NEW (Eight): LINK a platform key to the account (@Id = the account, @CredentialId = the platform key). One row, RowsAffected: 1 linked (a new link, or an inactive link switched on again), 0 it was already linked and active (idempotent),
--       -1 the account does not exist, -2 the credential does not exist, is not a platform key (Source 1, no owner), -3 the credential is not Active, -4 its provider is not active. A TenantAiAccountEvent row ('Key linked'), a
--       before/after ConfigAuditLog row (TableName TenantAiAccountKey, RecordId account-credential) and a ConfigVersion bump are written in the same transaction; the link row is never deleted.
--   9 = NEW (Nine): switch a platform key link on or off (@Id = the account, @CredentialId, @IsActive). RowsAffected: 1 done (also when the link already had that value: nothing is written), 0 there is no such link, -1 the account does not
--       exist, -3 and -4 only when switching ON: the credential is not Active or its provider is not active. 'Key linked' or 'Key unlinked' event, audit row and ConfigVersion bump when it changed.
-- Insert: id -1 = the diocese (or the parish, for a parish account) does not exist or is deleted; a parish account always takes its diocese from dbo.Parish; id -3 = the diocese or parish already has an account (checked in the transaction);
--   id -4 = a chosen model does not exist or is not active, id -6 = the default model is not one of the chosen models (or models were not chosen). RETIRED: id -2 (a chosen platform key is not a platform key) and id -5 (a chosen model is not
--   of the key's provider): a new account has no key yet, so the models are saved as they are and checked again at chat time and when a key exists (the numbers are never reused).
-- Update: RowsAffected -2 = a chosen model does not exist or is not active, -3 = the account has a usable key and a chosen model is of a provider it has no usable key for, -4 = the default model is not one of the chosen models. RETIRED: -1 (the
--   chosen platform key is not a platform key).
-- KEYS: @KeyMode, @PlatformCredentialId and @FallbackToPlatform are still ACCEPTED (an old caller that sends them does not break) but IGNORED: an insert stores KeyMode 1, no PlatformCredentialId and FallbackToPlatform 0, an update leaves the three
--   columns exactly as they are. The keys of a customer are its own client keys (usp_CustomerKey_Add) and its platform key links (ActionId 8 and 9); the customer save no longer needs a key.
-- MODELS (script 043, unchanged): @ModelIds is a comma separated list of AIAssistant.Model ids. NULL = leave the account's models as they are; an EMPTY text = "all" (the stored rows are removed); ids = exactly those models (replaced).
--   @DefaultModelId marks the default and must be one of @ModelIds. The models are saved in the SAME transaction as the account; a change writes a TenantAiAccountEvent row ('Models changed') and a ConfigAuditLog row.
-- STATUS (list and get) is derived and no longer from the budget only. StatusReason (tinyint): 0 none, 1 NO TOKEN BUDGET (the account has no budget and the key of its default model is a platform key with no budget of its own: a platform key with no
--   budget is refused by the access check), 2 NO USABLE KEY (no active own key and no active link to a usable platform key, see fn_AccountKey_Usable), 3 NO ALLOWED MODEL (usable keys but no allowed active model, fn_AccountModel_AllowedAll),
--   4 BALANCE BELOW THE RESERVE (the account's budget balance is under the setting MinReserveTokens), 5 DISABLED (IsEnabled = 0). The first that applies wins in the order 5, 2, 3, 1, 4. Status: 4 Disabled for reason 5, 3 Blocked for 1 to 4, else
--   2 Warning (used percent at or above the warn percent) or 1 Active. CHANGED against script 043: an account with an own client key and no budget is no longer Blocked (the access check does not limit a client key without a budget), and an account with
--   no usable key or no model is now Blocked (it could never answer). The Status values and the @StatusFilter values (1 to 4) are unchanged.
-- No scan per row: the list reads the matching accounts once into a table variable (the number of accounts is bounded by the dioceses and parishes), scores ONLY THE ROWS THAT ARE RETURNED (the page) by calling the two inline
--   functions of script 048 per row (index seeks on IX_ApiCredential_AccountId and PK_TenantAiAccountKey; OPTION (FORCE ORDER, LOOP JOIN, RECOMPILE)), and scores every matching account only when @StatusFilter is given (the filter needs it).
-- Measured at 5,000 accounts and 20,000 keys (db-test-account-keys.ps1, rolled back): page 1 about 0.3 s and 2,500 reads, page 100 sorted descending about 0.25 s, the filter by status Blocked about 1.7 s.
-- Indexes used: UX_TenantAiAccount_Diocese / UX_TenantAiAccount_Parish, UX_TokenBudget_Scope, IX_ApiCredential_AccountId, PK_TenantAiAccountKey, IX_TenantAiAccountKey_CredentialId, PK_TenantAiAccountModel.

-- AIAssistant.usp_TenantAccount_Manage, step 55: THE KEY'S TOKEN LIMIT DRIVES THE STATUS; NO ApplyToChildParishes (owner decisions 2026-12-09). Safe to run more than once. Depends on 003, 004, 005, 043, 047, 048, 051, 053.
-- Script 051 created this procedure; this script re-creates it (CREATE OR ALTER) so no applied script is edited. ActionIds are unchanged and in order: 1 insert (One), 2 update (Two), 3 RESERVED (Three; accounts are disabled, never
-- deleted: THROW), 4 get one (Four), 5 list (Five), 6 exists check (Six), 7 the keys of one account (Seven), 8 link a platform key (Eight), 9 switch a link (Nine). Parameters unchanged (@ApplyToChildParishes, @KeyMode,
-- @PlatformCredentialId and @FallbackToPlatform are accepted and IGNORED). Outcome codes of 1, 2, 8 and 9 unchanged.
-- CHANGES:
--   * ApplyToChildParishes is NEVER READ and never written: an insert stores 0, an update leaves the column alone, and every result still returns the column as the constant 0 (CAST(0 AS bit)) so the contract does not move.
--   * STATUS REASON (list and get; tinyint): 0 none, 1 RETIRED (was "no token budget", never returned again, never reused), 2 no usable key, 3 no allowed model, 4 THE TOKEN LIMIT OF THE KEY THAT SERVES THE DEFAULT MODEL IS USED UP
--     (that key has an active budget with HardStop 1 whose balance is under the setting MinReserveTokens: the chat answers "limit reached"), 5 disabled. The first that applies wins in the order 5, 2, 3, 4. Status: 4 Disabled (reason 5),
--     3 Blocked (2, 3, 4), else 2 Warning (that key's used percent reached its WarnAtPercent) else 1 Active. A key, own or platform, with NO active limit never blocks. Parish and diocese budgets are ignored everywhere.
--   * BalanceTokens, PeriodGrantedTokens and UsedPercent of a list row now come from the budget of the key that serves the account's default model (NULL when that key has no limit). The list sort BalanceTokens uses them.
--   * ActionId 4 result sets (SEVEN now): 1 the account, 2 the latest consent, 3 the keys (the rows of fn_AccountKey_List: the old 14 columns then TokenLimit, LimitPeriod, TokensUsed, TokensRemaining), 4 the BUDGETS = the active key budgets
--     (ScopeType 1) of the account's USABLE keys (same columns as before), 5 the allowed-user count, 6 the stored models, 7 (NEW) the models of each key: KeyId, ModelId, ModelCode, DisplayName, SizeTier.
--   * ActionId 5 (list): the same columns as before (ApplyToChildParishes constant 0); the scoring is the one above. ActionId 7: the key rows with the four new columns, then a second result set with the models of each key.
-- Performance: the list scores only the page rows unless it is filtered by status or sorted by the balance (then every matching account), with OPTION (LOOP JOIN, RECOMPILE) seeks of the inline functions of script 048.
-- Indexes used: UX_TenantAiAccount_Diocese / UX_TenantAiAccount_Parish, UX_TokenBudget_Scope, IX_ApiCredential_AccountId, PK_TenantAiAccountKey, IX_TenantAiAccountKey_CredentialId, PK_TenantAiAccountModel, PK_ApiCredentialModel, IX_AssistantRequest_CredentialId.
GO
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
    @KeyMode              tinyint        = NULL,   -- accepted, ignored (script 051)
    @PlatformCredentialId int            = NULL,   -- accepted, ignored (script 051)
    @FallbackToPlatform   bit            = NULL,   -- accepted, ignored (script 051)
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
    @SortDescending       bit            = 0,
    @ModelIds             nvarchar(max)  = NULL,
    @DefaultModelId       int            = NULL,
    @CredentialId         int            = NULL,
    @IsActive             bit            = NULL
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

        -- The models: -4 a model does not exist or is not active, -6 the default is not one of the chosen models. A new account has no key yet, so a model of any provider is accepted (it is checked again when a key exists and at chat time).
        DECLARE @InsIds TABLE (ModelId int NOT NULL PRIMARY KEY);
        IF @ModelIds IS NOT NULL
        BEGIN
            INSERT INTO @InsIds (ModelId)
            SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) FROM STRING_SPLIT(@ModelIds, N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'' AND TRY_CAST(LTRIM(RTRIM(s.value)) AS int) IS NOT NULL;

            IF EXISTS (SELECT 1 FROM @InsIds AS i LEFT JOIN AIAssistant.Model AS m ON m.Id = i.ModelId WHERE m.Id IS NULL OR m.IsActive = 0)
            BEGIN
                SELECT CAST(-4 AS int) AS Id;
                RETURN;
            END;

            IF @DefaultModelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @InsIds WHERE ModelId = @DefaultModelId)
            BEGIN
                SELECT CAST(-6 AS int) AS Id;
                RETURN;
            END;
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
                (@TenantType, @DioceseId, @ParishId, ISNULL(@IsEnabled, 0), 0, ISNULL(@DefaultLanguage, N'auto'), @AssistantName, @Greeting, @Tone,
                 @SupportContactTextEn, @SupportContactTextEs, 1, NULL, 0, ISNULL(@AllowAllUsers, 0), @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            SELECT @After = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Created', N'Account added.', @CreatedBy);
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'TenantAiAccount', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);

            IF EXISTS (SELECT 1 FROM @InsIds)
            BEGIN
                INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault, CreatedBy)
                SELECT @NewId, i.ModelId, CASE WHEN i.ModelId = @DefaultModelId THEN 1 ELSE 0 END, @CreatedBy FROM @InsIds AS i;
                SELECT @After = (SELECT x.ModelId, x.IsDefault FROM AIAssistant.TenantAiAccountModel AS x WHERE x.AccountId = @NewId ORDER BY x.ModelId FOR JSON PATH);
                INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy) VALUES (@NewId, N'Models changed', N'Allowed models set.', @CreatedBy);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'TenantAiAccountModel', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
            END;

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
        -- The models: -2 a model does not exist or is not active, -3 the account has a usable key and a model is of a provider it has no usable key for, -4 the default is not one of the chosen models.
        DECLARE @UpdIds TABLE (ModelId int NOT NULL PRIMARY KEY);
        IF @ModelIds IS NOT NULL
        BEGIN
            INSERT INTO @UpdIds (ModelId)
            SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) FROM STRING_SPLIT(@ModelIds, N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'' AND TRY_CAST(LTRIM(RTRIM(s.value)) AS int) IS NOT NULL;

            IF EXISTS (SELECT 1 FROM @UpdIds AS i LEFT JOIN AIAssistant.Model AS m ON m.Id = i.ModelId WHERE m.Id IS NULL OR m.IsActive = 0)
            BEGIN
                SELECT CAST(-2 AS int) AS RowsAffected;
                RETURN;
            END;

            DECLARE @UpdProviders TABLE (ProviderId int NOT NULL PRIMARY KEY);
            INSERT INTO @UpdProviders (ProviderId) SELECT DISTINCT u.ProviderId FROM AIAssistant.fn_AccountKey_Usable(@Id) AS u;

            IF EXISTS (SELECT 1 FROM @UpdProviders)
               AND EXISTS (SELECT 1 FROM @UpdIds AS i INNER JOIN AIAssistant.Model AS m ON m.Id = i.ModelId WHERE m.ProviderId NOT IN (SELECT ProviderId FROM @UpdProviders))
            BEGIN
                SELECT CAST(-3 AS int) AS RowsAffected;
                RETURN;
            END;

            IF @DefaultModelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @UpdIds WHERE ModelId = @DefaultModelId)
            BEGIN
                SELECT CAST(-4 AS int) AS RowsAffected;
                RETURN;
            END;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Before = (SELECT a.* FROM AIAssistant.TenantAiAccount AS a WHERE a.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.TenantAiAccount
            SET IsEnabled            = ISNULL(@IsEnabled, IsEnabled),
                DefaultLanguage      = ISNULL(@DefaultLanguage, DefaultLanguage),
                AssistantName        = @AssistantName,
                Greeting             = @Greeting,
                Tone                 = @Tone,
                SupportContactTextEn = @SupportContactTextEn,
                SupportContactTextEs = @SupportContactTextEs,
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

                IF @ModelIds IS NOT NULL
                BEGIN
                    DECLARE @ModelsBefore nvarchar(max), @ModelsAfter nvarchar(max);
                    SELECT @ModelsBefore = (SELECT x.ModelId, x.IsDefault FROM AIAssistant.TenantAiAccountModel AS x WHERE x.AccountId = @Id ORDER BY x.ModelId FOR JSON PATH);
                    DELETE FROM AIAssistant.TenantAiAccountModel WHERE AccountId = @Id;
                    INSERT INTO AIAssistant.TenantAiAccountModel (AccountId, ModelId, IsDefault, CreatedBy)
                    SELECT @Id, i.ModelId, CASE WHEN i.ModelId = @DefaultModelId THEN 1 ELSE 0 END, @UpdatedBy FROM @UpdIds AS i;
                    SELECT @ModelsAfter = (SELECT x.ModelId, x.IsDefault FROM AIAssistant.TenantAiAccountModel AS x WHERE x.AccountId = @Id ORDER BY x.ModelId FOR JSON PATH);
                    IF ISNULL(@ModelsBefore, N'') <> ISNULL(@ModelsAfter, N'')
                    BEGIN
                        INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy) VALUES (@Id, N'Models changed', N'Allowed models changed.', @UpdatedBy);
                        INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                        VALUES (N'TenantAiAccountModel', CAST(@Id AS nvarchar(50)), N'Update', @ModelsBefore, @ModelsAfter, @UpdatedBy);
                    END;
                END;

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
        -- the facts of the status reason, read for this one account (plain seeks): the usable keys, the allowed models and the KEY THAT SERVES THE DEFAULT MODEL with its token limit (script 053)
        DECLARE @UsableKeyCount int, @ModelCount int, @DefaultKeyId int;
        SELECT @UsableKeyCount = COUNT(1) FROM AIAssistant.fn_AccountKey_Usable(@Id);
        SELECT @ModelCount = COUNT(1), @DefaultKeyId = MAX(CASE WHEN dm.IsDefault = 1 THEN dm.CredentialId END) FROM AIAssistant.fn_AccountModel_AllowedAll(@Id) AS dm;

        SELECT a.Id, a.TenantType, a.DioceseId, d.Name AS DioceseName, a.ParishId, p.Name AS ParishName, ISNULL(p.Name, d.Name) AS TenantName,
               a.IsEnabled, CAST(0 AS bit) AS ApplyToChildParishes, a.DefaultLanguage, a.AssistantName, a.Greeting, a.Tone, a.SupportContactTextEn, a.SupportContactTextEs,
               a.KeyMode, a.PlatformCredentialId, a.FallbackToPlatform, a.AllowAllUsers, a.CreatedAt, a.UpdatedAt,
               CAST(CASE r.Reason WHEN 5 THEN 4 WHEN 0 THEN CASE WHEN b.PeriodGrantedTokens > 0 AND (b.PeriodGrantedTokens - b.BalanceTokens) * 100 >= CAST(b.WarnAtPercent AS bigint) * b.PeriodGrantedTokens THEN 2 ELSE 1 END ELSE 3 END AS tinyint) AS Status,
               CAST(r.Reason AS tinyint) AS StatusReason
        FROM AIAssistant.TenantAiAccount AS a
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        LEFT JOIN AIAssistant.TokenBudget AS b ON b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = @DefaultKeyId
        CROSS APPLY (SELECT CASE WHEN a.IsEnabled = 0 THEN 5
                                 WHEN @UsableKeyCount = 0 THEN 2
                                 WHEN @ModelCount = 0 THEN 3
                                 WHEN b.Id IS NOT NULL AND b.HardStop = 1 AND b.BalanceTokens < @MinReserve THEN 4
                                 ELSE 0 END AS Reason) AS r
        WHERE a.Id = @Id;

        SELECT TOP (1) c.Id, c.DataPolicyVersion, c.ProviderId, pr.Name AS ProviderName, c.AcceptedByName, c.AcceptedOn, c.Reference
        FROM AIAssistant.TenantConsent AS c
        LEFT JOIN AIAssistant.Provider AS pr ON pr.Id = c.ProviderId
        WHERE c.AccountId = @Id
        ORDER BY c.Id DESC;

        SELECT l.KeyId, l.Source, l.ProviderId, l.ProviderName, l.ProviderKind, l.Label, l.Last4, l.Status, l.IsLinkActive, l.ExpiresOn, l.LastValidatedOn, l.CreatedAt, l.ModelCount, l.UsedForProvider,
               l.TokenLimit, l.LimitPeriod, l.TokensUsed, l.TokensRemaining
        FROM AIAssistant.fn_AccountKey_List(@Id) AS l
        ORDER BY l.ProviderName, l.Source DESC, l.KeyId DESC;

        -- the budgets: the active token limits of the account's USABLE keys (an own key and a linked platform key); parish and diocese budgets are ignored since script 054
        SELECT b.Id, b.ScopeType, b.ScopeId, b.CountsKeySource, b.PeriodType, b.MonthlyAllowance, b.WarnAtPercent, b.HardStop, b.IsActive, b.BalanceTokens,
               b.PeriodGrantedTokens, b.ExpiresOn, b.NextResetOn,
               CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent
        FROM AIAssistant.fn_AccountKey_Usable(@Id) AS uk
        INNER JOIN AIAssistant.TokenBudget AS b ON b.ScopeType = 1 AND b.ScopeId = uk.CredentialId AND b.IsActive = 1
        ORDER BY b.Id;

        SELECT COUNT(1) AS AllowedUserCount FROM AIAssistant.TenantAiUserAccess WHERE AccountId = @Id AND IsAllowed = 1;

        -- the stored models (no row = all): IsStale = 1 when the account has a usable key and the model is of a provider the account has no usable key for
        DECLARE @KeyProviders TABLE (ProviderId int NOT NULL PRIMARY KEY);
        INSERT INTO @KeyProviders (ProviderId) SELECT DISTINCT u.ProviderId FROM AIAssistant.fn_AccountKey_Usable(@Id) AS u;

        SELECT am.ModelId, m.DisplayName, m.ModelCode, m.SizeTier, am.IsDefault, m.ProviderId, pr.Name AS ProviderName, m.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM @KeyProviders) AND NOT EXISTS (SELECT 1 FROM @KeyProviders AS kp WHERE kp.ProviderId = m.ProviderId) THEN 1 ELSE 0 END AS bit) AS IsStale
        FROM AIAssistant.TenantAiAccountModel AS am
        INNER JOIN AIAssistant.Model AS m ON m.Id = am.ModelId
        INNER JOIN AIAssistant.Provider AS pr ON pr.Id = m.ProviderId
        WHERE am.AccountId = @Id
        ORDER BY ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;

        -- the models each key of the account was bought for (the key's own restriction, script 053; a key with no row serves every model of its provider)
        SELECT l.KeyId, m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier
        FROM AIAssistant.fn_AccountKey_List(@Id) AS l
        INNER JOIN AIAssistant.ApiCredentialModel AS cm ON cm.CredentialId = l.KeyId
        INNER JOIN AIAssistant.Model AS m ON m.Id = cm.ModelId
        ORDER BY l.KeyId DESC, ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- 1. the matching accounts, read once (bounded by the number of dioceses and parishes that have an account)
        DECLARE @Matched TABLE (Id int NOT NULL PRIMARY KEY, TenantType tinyint NOT NULL, DioceseId int NOT NULL, DioceseName nvarchar(500) NULL, ParishId int NULL, ParishName nvarchar(500) NULL, TenantName nvarchar(500) NULL,
                                IsEnabled bit NOT NULL, KeyMode tinyint NOT NULL, UpdatedAt datetime2 NULL);
        INSERT INTO @Matched (Id, TenantType, DioceseId, DioceseName, ParishId, ParishName, TenantName, IsEnabled, KeyMode, UpdatedAt)
        SELECT a.Id, a.TenantType, a.DioceseId, d.Name, a.ParishId, p.Name, ISNULL(p.Name, d.Name), a.IsEnabled, a.KeyMode, a.UpdatedAt
        FROM AIAssistant.TenantAiAccount AS a
        INNER JOIN dbo.Diocese AS d ON d.Id = a.DioceseId
        LEFT JOIN dbo.Parish AS p ON p.Id = a.ParishId
        WHERE (@TenantType IS NULL OR a.TenantType = @TenantType)
          AND (@DioceseId IS NULL OR a.DioceseId = @DioceseId)
          AND (@IsEnabled IS NULL OR a.IsEnabled = @IsEnabled)
          AND (@Search IS NULL OR ISNULL(p.Name, d.Name) LIKE @Search + N'%' OR d.Name LIKE @Search + N'%');

        -- 2. the scoring (Reason, Status and the limit of the key that serves the default model). It is needed for EVERY matching account only when the list is filtered by status or sorted by the balance; otherwise
        --    only for the rows of the page (step 4). The same statement is written twice because a procedure cannot share a statement.
        DECLARE @Scored TABLE (Id int NOT NULL PRIMARY KEY, Reason tinyint NOT NULL, Status tinyint NOT NULL, BalanceTokens bigint NULL, PeriodGrantedTokens bigint NULL, UsedPercent decimal(9, 2) NULL);
        DECLARE @ScoreAll bit = CASE WHEN @StatusFilter IS NOT NULL OR @SortBy = N'BalanceTokens' THEN 1 ELSE 0 END;
        IF @ScoreAll = 1
            INSERT INTO @Scored (Id, Reason, Status, BalanceTokens, PeriodGrantedTokens, UsedPercent)
            SELECT m.Id, r.Reason, CAST(CASE r.Reason WHEN 5 THEN 4 WHEN 0 THEN CASE WHEN bud.IsWarn = 1 THEN 2 ELSE 1 END ELSE 3 END AS tinyint), bud.BalanceTokens, bud.PeriodGrantedTokens, bud.UsedPercent
            FROM @Matched AS m
            OUTER APPLY (SELECT COUNT(1) AS ModelCount, MAX(CASE WHEN dm.IsDefault = 1 THEN dm.CredentialId END) AS DefaultKeyId FROM AIAssistant.fn_AccountModel_AllowedAll(m.Id) AS dm) AS dk
            OUTER APPLY (SELECT b.BalanceTokens, b.PeriodGrantedTokens, b.HardStop,
                                CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent,
                                CAST(CASE WHEN b.PeriodGrantedTokens > 0 AND (b.PeriodGrantedTokens - b.BalanceTokens) * 100 >= CAST(b.WarnAtPercent AS bigint) * b.PeriodGrantedTokens THEN 1 ELSE 0 END AS bit) AS IsWarn
                         FROM AIAssistant.TokenBudget AS b WHERE b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = dk.DefaultKeyId) AS bud
            CROSS APPLY (SELECT CAST(CASE WHEN m.IsEnabled = 0 THEN 5
                                          WHEN NOT EXISTS (SELECT 1 FROM AIAssistant.fn_AccountKey_Usable(m.Id)) THEN 2
                                          WHEN dk.ModelCount = 0 THEN 3
                                          WHEN bud.HardStop = 1 AND bud.BalanceTokens < @MinReserve THEN 4
                                          ELSE 0 END AS tinyint) AS Reason) AS r
            OPTION (LOOP JOIN, RECOMPILE);   -- one seek-based call of the functions per account

        -- 3. the page of ids, in the requested order
        DECLARE @PageIds TABLE (Ord int IDENTITY(1, 1) NOT NULL PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @PageIds (Id)
        SELECT m.Id
        FROM @Matched AS m
        LEFT JOIN @Scored AS s ON s.Id = m.Id
        WHERE @StatusFilter IS NULL OR s.Status = @StatusFilter
        ORDER BY CASE WHEN @SortBy = N'TenantName' AND @SortDescending = 1 THEN m.TenantName END DESC,
                 CASE WHEN ISNULL(@SortBy, N'TenantName') = N'TenantName' AND @SortDescending = 0 THEN m.TenantName END ASC,
                 CASE WHEN @SortBy = N'BalanceTokens' AND @SortDescending = 1 THEN s.BalanceTokens END DESC,
                 CASE WHEN @SortBy = N'BalanceTokens' AND @SortDescending = 0 THEN s.BalanceTokens END ASC,
                 CASE WHEN @SortBy = N'UpdatedAt' AND @SortDescending = 1 THEN m.UpdatedAt END DESC,
                 CASE WHEN @SortBy = N'UpdatedAt' AND @SortDescending = 0 THEN m.UpdatedAt END ASC,
                 m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);   -- the table variables hold up to a few thousand rows: let the optimizer see their size

        -- 4. score the rows of the page only (when step 2 did not score every account)
        IF @ScoreAll = 0
            INSERT INTO @Scored (Id, Reason, Status, BalanceTokens, PeriodGrantedTokens, UsedPercent)
            SELECT m.Id, r.Reason, CAST(CASE r.Reason WHEN 5 THEN 4 WHEN 0 THEN CASE WHEN bud.IsWarn = 1 THEN 2 ELSE 1 END ELSE 3 END AS tinyint), bud.BalanceTokens, bud.PeriodGrantedTokens, bud.UsedPercent
            FROM @PageIds AS pg
            INNER JOIN @Matched AS m ON m.Id = pg.Id
            OUTER APPLY (SELECT COUNT(1) AS ModelCount, MAX(CASE WHEN dm.IsDefault = 1 THEN dm.CredentialId END) AS DefaultKeyId FROM AIAssistant.fn_AccountModel_AllowedAll(m.Id) AS dm) AS dk
            OUTER APPLY (SELECT b.BalanceTokens, b.PeriodGrantedTokens, b.HardStop,
                                CASE WHEN b.PeriodGrantedTokens > 0 THEN CAST((b.PeriodGrantedTokens - b.BalanceTokens) * 100.0 / b.PeriodGrantedTokens AS decimal(9, 2)) END AS UsedPercent,
                                CAST(CASE WHEN b.PeriodGrantedTokens > 0 AND (b.PeriodGrantedTokens - b.BalanceTokens) * 100 >= CAST(b.WarnAtPercent AS bigint) * b.PeriodGrantedTokens THEN 1 ELSE 0 END AS bit) AS IsWarn
                         FROM AIAssistant.TokenBudget AS b WHERE b.IsActive = 1 AND b.ScopeType = 1 AND b.ScopeId = dk.DefaultKeyId) AS bud
            CROSS APPLY (SELECT CAST(CASE WHEN m.IsEnabled = 0 THEN 5
                                          WHEN NOT EXISTS (SELECT 1 FROM AIAssistant.fn_AccountKey_Usable(m.Id)) THEN 2
                                          WHEN dk.ModelCount = 0 THEN 3
                                          WHEN bud.HardStop = 1 AND bud.BalanceTokens < @MinReserve THEN 4
                                          ELSE 0 END AS tinyint) AS Reason) AS r
            OPTION (FORCE ORDER, LOOP JOIN, RECOMPILE);   -- the page rows first, then one seek-based call of the functions per page row

        -- 5. the rows of the page, in order
        SELECT m.Id, m.TenantType, m.DioceseId, m.DioceseName, m.ParishId, m.ParishName, m.TenantName, m.IsEnabled, CAST(0 AS bit) AS ApplyToChildParishes, m.KeyMode,
               s.BalanceTokens, s.PeriodGrantedTokens, s.UsedPercent, s.Status, s.Reason AS StatusReason,
               m.UpdatedAt,
               (SELECT COUNT(1) FROM AIAssistant.TenantAiUserAccess AS u WHERE u.AccountId = m.Id AND u.IsAllowed = 1) AS AllowedUserCount,
               (SELECT TOP (1) pr.Name FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.Provider AS pr ON pr.Id = k.ProviderId
                WHERE k.AccountId = m.Id AND k.Status = 1 ORDER BY k.Id DESC) AS ClientProviderName
        FROM @PageIds AS pg
        INNER JOIN @Matched AS m ON m.Id = pg.Id
        INNER JOIN @Scored AS s ON s.Id = m.Id
        ORDER BY pg.Ord
        OPTION (RECOMPILE);

        -- 6. the total count
        SELECT COUNT(1) AS TotalCount FROM @Matched AS m LEFT JOIN @Scored AS s ON s.Id = m.Id WHERE @StatusFilter IS NULL OR s.Status = @StatusFilter
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- exists check
        SELECT TOP (1) Id FROM AIAssistant.TenantAiAccount
        WHERE (@TenantType = 1 AND TenantType = 1 AND DioceseId = @DioceseId) OR (@TenantType = 2 AND TenantType = 2 AND ParishId = @ParishId);
    ELSE IF @ActionId = 7   -- the keys of one account (own keys and linked platform keys), then the models of each key
    BEGIN
        SELECT l.KeyId, l.Source, l.ProviderId, l.ProviderName, l.ProviderKind, l.Label, l.Last4, l.Status, l.IsLinkActive, l.ExpiresOn, l.LastValidatedOn, l.CreatedAt, l.ModelCount, l.UsedForProvider,
               l.TokenLimit, l.LimitPeriod, l.TokensUsed, l.TokensRemaining
        FROM AIAssistant.fn_AccountKey_List(@Id) AS l
        ORDER BY l.ProviderName, l.Source DESC, l.KeyId DESC;

        SELECT l.KeyId, m.Id AS ModelId, m.ModelCode, m.DisplayName, m.SizeTier
        FROM AIAssistant.fn_AccountKey_List(@Id) AS l
        INNER JOIN AIAssistant.ApiCredentialModel AS cm ON cm.CredentialId = l.KeyId
        INNER JOIN AIAssistant.Model AS m ON m.Id = cm.ModelId
        ORDER BY l.KeyId DESC, ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 8   -- link a platform key to the account
    BEGIN
        DECLARE @LinkRows int, @KeySource tinyint, @KeyOwner int, @KeyStatus tinyint, @KeyProviderId int, @LinkWas bit;

        IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE Id = @Id)
            SET @LinkRows = -1;
        ELSE
        BEGIN
            SELECT @KeySource = k.Source, @KeyOwner = k.AccountId, @KeyStatus = k.Status, @KeyProviderId = k.ProviderId FROM AIAssistant.ApiCredential AS k WHERE k.Id = @CredentialId;
            IF @KeySource IS NULL OR @KeySource <> 1 OR @KeyOwner IS NOT NULL SET @LinkRows = -2;
            ELSE IF @KeyStatus <> 1 SET @LinkRows = -3;
            ELSE IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @KeyProviderId AND IsActive = 1) SET @LinkRows = -4;
        END;

        IF @LinkRows IS NULL
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @LinkWas = IsActive FROM AIAssistant.TenantAiAccountKey WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @Id AND CredentialId = @CredentialId;
                IF @LinkWas IS NULL
                BEGIN
                    INSERT INTO AIAssistant.TenantAiAccountKey (AccountId, CredentialId, IsActive, CreatedBy) VALUES (@Id, @CredentialId, 1, @CreatedBy);
                    SET @LinkRows = 1;
                END
                ELSE IF @LinkWas = 0
                BEGIN
                    UPDATE AIAssistant.TenantAiAccountKey SET IsActive = 1, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE AccountId = @Id AND CredentialId = @CredentialId;
                    SET @LinkRows = 1;
                END
                ELSE
                    SET @LinkRows = 0;

                IF @LinkRows = 1
                BEGIN
                    SELECT @After = (SELECT x.AccountId, x.CredentialId, x.IsActive FROM AIAssistant.TenantAiAccountKey AS x WHERE x.AccountId = @Id AND x.CredentialId = @CredentialId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                    SET @Before = CASE WHEN @LinkWas IS NULL THEN NULL ELSE (SELECT @Id AS AccountId, @CredentialId AS CredentialId, CAST(@LinkWas AS bit) AS IsActive FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END;
                    INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
                    VALUES (@Id, N'Key linked', CONCAT(N'Platform key ', @CredentialId, N' linked.'), @CreatedBy);
                    INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                    VALUES (N'TenantAiAccountKey', CONCAT(@Id, N'-', @CredentialId), CASE WHEN @LinkWas IS NULL THEN N'Insert' ELSE N'Update' END, @Before, @After, @CreatedBy);
                    UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
                END;
                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH
        END;
        SELECT @LinkRows AS RowsAffected;
    END
    ELSE IF @ActionId = 9   -- switch a platform key link on or off
    BEGIN
        DECLARE @SwitchRows int, @SwitchWas bit, @SwStatus tinyint, @SwProviderId int;

        IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccount WHERE Id = @Id)
            SET @SwitchRows = -1;
        ELSE IF NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiAccountKey WHERE AccountId = @Id AND CredentialId = @CredentialId)
            SET @SwitchRows = 0;
        ELSE IF @IsActive = 1
        BEGIN
            SELECT @SwStatus = k.Status, @SwProviderId = k.ProviderId FROM AIAssistant.ApiCredential AS k WHERE k.Id = @CredentialId;
            IF @SwStatus <> 1 SET @SwitchRows = -3;
            ELSE IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @SwProviderId AND IsActive = 1) SET @SwitchRows = -4;
        END;

        IF @SwitchRows IS NULL
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @SwitchWas = IsActive FROM AIAssistant.TenantAiAccountKey WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @Id AND CredentialId = @CredentialId;
                SET @SwitchRows = 1;
                IF @SwitchWas IS NOT NULL AND @SwitchWas <> ISNULL(@IsActive, @SwitchWas)
                BEGIN
                    UPDATE AIAssistant.TenantAiAccountKey SET IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE AccountId = @Id AND CredentialId = @CredentialId;
                    SET @Before = (SELECT @Id AS AccountId, @CredentialId AS CredentialId, CAST(@SwitchWas AS bit) AS IsActive FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                    SELECT @After = (SELECT x.AccountId, x.CredentialId, x.IsActive FROM AIAssistant.TenantAiAccountKey AS x WHERE x.AccountId = @Id AND x.CredentialId = @CredentialId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                    INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
                    VALUES (@Id, CASE WHEN @IsActive = 1 THEN N'Key linked' ELSE N'Key unlinked' END, CONCAT(N'Platform key ', @CredentialId, CASE WHEN @IsActive = 1 THEN N' linked.' ELSE N' unlinked.' END), @UpdatedBy);
                    INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                    VALUES (N'TenantAiAccountKey', CONCAT(@Id, N'-', @CredentialId), N'Update', @Before, @After, @UpdatedBy);
                    UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
                END;
                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                THROW;
            END CATCH
        END;
        SELECT @SwitchRows AS RowsAffected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_TenantUser_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_TenantUser_Manage: the users Acutis staff allow to use the assistant, chosen on the Add page of an AI Customer. Safe to run more than once.
-- Depends on 003. The users come from dbo.UserDetails; the "candidates" of an account are its own scope:
--   a parish account: the users of that parish; a diocese account: the users of the diocese with no parish, plus the users of every parish of the diocese
--   when the account's ApplyToChildParishes = 1. Inactive and deleted users are never candidates. A user outside that scope can never be allowed (no row is written).
-- @ActionId, in ascending order with no gaps: 1 = allow or stop allowing one user (DefaultNumber.One), 2 = replace the allowed set with a list (Two),
--   3 = RESERVED (Three; a user is stopped with IsAllowed = 0, the row and its dates are kept: the action ends in THROW),
--   4 = get the ids of the allowed users (Four), 5 = get the candidate list (Five): one page, then the total count.
-- Rows are never deleted: revoking sets IsAllowed = 0, RevokedBy and RevokedOn; allowing again clears them and sets GrantedBy and GrantedOn.
-- Every change writes a TenantAiAccountEvent row and bumps ConfigVersion. The audit columns come from the signed-in user, never from the request.
-- Indexes used: UX_TenantAiUserAccess_Account_User, IX_TenantAiUserAccess_UserId; dbo.UserDetails by DioceseId / ParishId (existing indexes).

-- AIAssistant.usp_TenantUser_Manage, step 58: NO "APPLY TO CHILD PARISHES" (owner decision 2026-12-09: the owner hides the option and does not want it). Safe to run more than once. Depends on 003, 008, 054.
-- Script 008 created this procedure; this script re-creates it (CREATE OR ALTER) so no applied script is edited. The only change: TenantAiAccount.ApplyToChildParishes is NEVER READ. The candidates (and the users that can be allowed) of
--   a parish account (TenantType 2) are the users of that parish; of a diocese account (TenantType 1) ONLY the users of the diocese with no parish (u.ParishId IS NULL): a parish user is served by the account of his own parish
--   (script 054), never by the diocese account, so he can never be allowed on it. An existing row whose flag is 1 behaves like a row whose flag is 0.
-- @ActionId, in ascending order with no gaps (all unchanged): 1 = allow or stop allowing one user (One), 2 = replace the allowed set with a list (Two), 3 = RESERVED (Three; THROW), 4 = the ids of the allowed users (Four),
--   5 = the candidate list, one page then the total count (Five). Rows are never deleted. Audit columns come from the signed-in user.
-- Indexes used: UX_TenantAiUserAccess_Account_User, IX_TenantAiUserAccess_UserId; dbo.UserDetails by DioceseId / ParishId (existing indexes).
GO
CREATE OR ALTER PROCEDURE AIAssistant.usp_TenantUser_Manage
    @ActionId       int,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @IsAllowed      bit           = NULL,
    @Language       nvarchar(10)  = NULL,
    @UserIds        nvarchar(max) = NULL,   -- comma separated user ids for ActionId 2
    @ParishId       int           = NULL,   -- list filter: only the users of this parish
    @OnlyAllowed    bit           = NULL,   -- list filter: only the allowed users
    @GrantedBy      int           = NULL,
    @RevokedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- allow or stop allowing one user
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Rows int = 0;

            IF EXISTS (SELECT 1
                       FROM AIAssistant.TenantAiAccount AS a
                       INNER JOIN dbo.UserDetails AS u ON u.Id = @UserId AND u.IsActive = 1 AND u.IsDeleted = 0
                       WHERE a.Id = @AccountId
                         AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                           OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND u.ParishId IS NULL)))
            BEGIN
                MERGE AIAssistant.TenantAiUserAccess AS target
                USING (SELECT @AccountId AS AccountId, @UserId AS UserId) AS source
                ON target.AccountId = source.AccountId AND target.UserId = source.UserId
                WHEN MATCHED AND (target.IsAllowed <> @IsAllowed OR ISNULL(target.Language, N'') <> ISNULL(@Language, N'')) THEN
                    UPDATE SET IsAllowed = @IsAllowed, Language = @Language,
                               GrantedBy = CASE WHEN @IsAllowed = 1 THEN @GrantedBy ELSE target.GrantedBy END,
                               GrantedOn = CASE WHEN @IsAllowed = 1 AND target.IsAllowed = 0 THEN SYSUTCDATETIME() ELSE target.GrantedOn END,
                               RevokedBy = CASE WHEN @IsAllowed = 0 THEN @RevokedBy ELSE NULL END,
                               RevokedOn = CASE WHEN @IsAllowed = 0 THEN SYSUTCDATETIME() ELSE NULL END
                WHEN NOT MATCHED BY TARGET THEN
                    INSERT (AccountId, UserId, IsAllowed, Language, GrantedBy, RevokedBy, RevokedOn)
                    VALUES (@AccountId, @UserId, @IsAllowed, @Language, @GrantedBy, CASE WHEN @IsAllowed = 0 THEN @RevokedBy END, CASE WHEN @IsAllowed = 0 THEN SYSUTCDATETIME() END);
                SET @Rows = @@ROWCOUNT;

                IF @Rows > 0
                BEGIN
                    INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
                    VALUES (@AccountId, CASE WHEN @IsAllowed = 1 THEN N'UserAllowed' ELSE N'UserStopped' END, CONCAT(N'User ', @UserId), CASE WHEN @IsAllowed = 1 THEN @GrantedBy ELSE @RevokedBy END);
                    UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
                END;
            END;
            COMMIT TRANSACTION;
            SELECT @Rows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- replace the allowed set with the list
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Wanted TABLE (UserId int NOT NULL PRIMARY KEY);
            INSERT INTO @Wanted (UserId)
            SELECT DISTINCT TRY_CAST(value AS int) FROM STRING_SPLIT(ISNULL(@UserIds, N''), N',') WHERE TRY_CAST(value AS int) IS NOT NULL;

            DECLARE @Candidate TABLE (UserId int NOT NULL PRIMARY KEY);
            INSERT INTO @Candidate (UserId)
            SELECT u.Id
            FROM AIAssistant.TenantAiAccount AS a
            INNER JOIN dbo.UserDetails AS u ON u.IsActive = 1 AND u.IsDeleted = 0
            WHERE a.Id = @AccountId
              AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND u.ParishId IS NULL));

            DECLARE @Changed TABLE (UserId int NOT NULL, NowAllowed bit NOT NULL);

            -- stop the allowed users that are not in the list
            UPDATE x SET IsAllowed = 0, RevokedBy = @RevokedBy, RevokedOn = SYSUTCDATETIME()
            OUTPUT inserted.UserId, inserted.IsAllowed INTO @Changed (UserId, NowAllowed)
            FROM AIAssistant.TenantAiUserAccess AS x
            WHERE x.AccountId = @AccountId AND x.IsAllowed = 1 AND NOT EXISTS (SELECT 1 FROM @Wanted AS w WHERE w.UserId = x.UserId);

            -- allow again the stopped users that are in the list and in scope
            UPDATE x SET IsAllowed = 1, GrantedBy = @GrantedBy, GrantedOn = SYSUTCDATETIME(), RevokedBy = NULL, RevokedOn = NULL
            OUTPUT inserted.UserId, inserted.IsAllowed INTO @Changed (UserId, NowAllowed)
            FROM AIAssistant.TenantAiUserAccess AS x
            WHERE x.AccountId = @AccountId AND x.IsAllowed = 0 AND EXISTS (SELECT 1 FROM @Wanted AS w INNER JOIN @Candidate AS c ON c.UserId = w.UserId WHERE w.UserId = x.UserId);

            -- allow the new users that are in the list and in scope
            INSERT INTO AIAssistant.TenantAiUserAccess (AccountId, UserId, IsAllowed, GrantedBy)
            OUTPUT inserted.UserId, inserted.IsAllowed INTO @Changed (UserId, NowAllowed)
            SELECT @AccountId, w.UserId, 1, @GrantedBy
            FROM @Wanted AS w
            INNER JOIN @Candidate AS c ON c.UserId = w.UserId
            WHERE NOT EXISTS (SELECT 1 FROM AIAssistant.TenantAiUserAccess AS x WHERE x.AccountId = @AccountId AND x.UserId = w.UserId);

            DECLARE @ChangedCount int = (SELECT COUNT(1) FROM @Changed);
            IF @ChangedCount > 0
            BEGIN
                INSERT INTO AIAssistant.TenantAiAccountEvent (AccountId, EventType, Detail, ChangedBy)
                SELECT @AccountId, CASE WHEN NowAllowed = 1 THEN N'UserAllowed' ELSE N'UserStopped' END, CONCAT(N'User ', UserId), CASE WHEN NowAllowed = 1 THEN @GrantedBy ELSE @RevokedBy END
                FROM @Changed;
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @ChangedCount AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved: a user is stopped, never deleted
        THROW 50003, 'A user is stopped with IsAllowed = 0 and the row is kept; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- ids of the allowed users
        SELECT UserId FROM AIAssistant.TenantAiUserAccess WHERE AccountId = @AccountId AND IsAllowed = 1 ORDER BY UserId;
    ELSE IF @ActionId = 5   -- candidate list: one page, then the total count
    BEGIN
        ;WITH Candidate AS
        (
            SELECT u.Id AS UserId, LTRIM(CONCAT(u.FirstName, N' ', u.LastName)) AS FullName, u.Email, r.Name AS RoleName, u.ParishId, p.Name AS ParishName,
                   CAST(ISNULL(x.IsAllowed, 0) AS bit) AS IsAllowed, x.Language
            FROM AIAssistant.TenantAiAccount AS a
            INNER JOIN dbo.UserDetails AS u ON u.IsActive = 1 AND u.IsDeleted = 0
                   AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                     OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND u.ParishId IS NULL))
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId
            LEFT JOIN AIAssistant.TenantAiUserAccess AS x ON x.AccountId = a.Id AND x.UserId = u.Id
            WHERE a.Id = @AccountId
              AND (@ParishId IS NULL OR u.ParishId = @ParishId)
              AND (@OnlyAllowed IS NULL OR @OnlyAllowed = 0 OR x.IsAllowed = 1)
              AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        )
        SELECT c.UserId, c.FullName, c.Email, c.RoleName, c.ParishId, c.ParishName, c.IsAllowed, c.Language
        FROM Candidate AS c
        ORDER BY CASE WHEN @SortBy = N'FullName' AND @SortDescending = 1 THEN c.FullName END DESC,
                 CASE WHEN ISNULL(@SortBy, N'FullName') = N'FullName' AND @SortDescending = 0 THEN c.FullName END ASC,
                 CASE WHEN @SortBy = N'Email' AND @SortDescending = 1 THEN c.Email END DESC,
                 CASE WHEN @SortBy = N'Email' AND @SortDescending = 0 THEN c.Email END ASC,
                 CASE WHEN @SortBy = N'RoleName' AND @SortDescending = 1 THEN c.RoleName END DESC,
                 CASE WHEN @SortBy = N'RoleName' AND @SortDescending = 0 THEN c.RoleName END ASC,
                 c.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.TenantAiAccount AS a
        INNER JOIN dbo.UserDetails AS u ON u.IsActive = 1 AND u.IsDeleted = 0
               AND ((a.TenantType = 2 AND u.ParishId = a.ParishId)
                 OR (a.TenantType = 1 AND u.DioceseId = a.DioceseId AND u.ParishId IS NULL))
        LEFT JOIN AIAssistant.TenantAiUserAccess AS x ON x.AccountId = a.Id AND x.UserId = u.Id
        WHERE a.Id = @AccountId
          AND (@ParishId IS NULL OR u.ParishId = @ParishId)
          AND (@OnlyAllowed IS NULL OR @OnlyAllowed = 0 OR x.IsAllowed = 1)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

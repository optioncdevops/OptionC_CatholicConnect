-- AIAssistant script 011: the procedures of the AI Providers & Models page.
-- usp_Provider_Manage, usp_Model_Manage, usp_TokenWeight_Manage.
-- Depends on: 002, 010.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md). Comments that cite a script number (for example "script 054") mean the numbered scripts
-- of the history before the rebuild of 2026-12-14; README.md ("Earlier script numbers") maps each of them to a file of this set.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ======================================================================================================================================================
-- usp_Provider_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_Provider_Manage: the provider catalogue of the AI Providers & Models page of the Acutis portal (menu feature 28). Safe to run more than once. Depends on 001, 002.
-- The four providers (one per kind) are seeded by script 002; staff activate or deactivate them and set the display name and the base URL here. A provider is never deleted.
-- Whether a base URL is acceptable (https, not a private or loopback address unless the provider kind is a local one) is decided by the API before this procedure runs.
--
-- @ActionId, in ascending order with no gaps: 1 = RESERVED (DefaultNumber.One; a provider is not added by staff: the kinds are seeded, the action ends in THROW),
--   2 = update a provider (Two): display name, base URL (NULL = the provider's public endpoint) and the active flag; returns RowsAffected (0 = no such provider); writes a before/after
--   ConfigAuditLog row and bumps ConfigVersion in the same transaction, 3 = RESERVED (Three; providers are deactivated, never deleted: the action ends in THROW),
--   4 = get one provider (Four): the row the API needs to apply the rules of its kind, 5 = the provider catalogue (Five): every provider with its number of models and of active models;
--   bounded and tiny (one row per provider kind), so it returns the whole list and is not paged.
-- Indexes used: PK_Provider, IX_Model_ProviderId (created here when missing: the model count per provider and the model list read through it).

-- AIAssistant.usp_Provider_Manage, step 40: STAFF CAN ADD AN OPENAI COMPATIBLE PROVIDER (owner decision 2026-12-08). Safe to run more than once. Depends on 002, 021.
-- Script 021 created this procedure with ActionId 1 RESERVED (a provider was not added by staff). This script re-creates it (CREATE OR ALTER) with every other action of 021 unchanged:
--
-- @ActionId, in ascending order with no gaps: 1 = ADD A PROVIDER (DefaultNumber.One, was reserved): kind 4 ONLY (an OpenAI compatible API: the service already has the adapter), a name, a code of the characters
--   a-z, 0-9 and - (at most 50), and an https BaseUrl that includes the version path (for example https://api.x.ai/v1). Id -1 = a provider with this code already exists (checked under UPDLOCK, HOLDLOCK
--   inside the transaction; the unique index UX_Provider_Code is the backstop), Id -2 = the kind is not 4, the code is not a slug, the name is blank or the BaseUrl is not an https address; returns the new Id.
--   The new provider is Active with HasAdapter 1. A ConfigAuditLog row is written and ConfigVersion bumped in the same transaction. The API has already screened the URL with OutboundUrlPolicy
--   (no credentials, no query, no private or loopback address); this procedure keeps only the shape guard, so a direct call cannot store a non-https address.
--   2 = update a provider (Two): display name, base URL (NULL = the provider's public endpoint) and the active flag; returns RowsAffected (0 = no such provider),
--   3 = RESERVED (Three; providers are deactivated, never deleted: the action ends in THROW),
--   4 = get one provider (Four), 5 = the provider catalogue (Five): every provider with its number of models and of active models; bounded and tiny, so it returns the whole list and is not paged.
-- Indexes used: PK_Provider, UX_Provider_Code, IX_Model_ProviderId.
GO
-- AIAssistant.usp_Provider_Manage, step 40: STAFF CAN ADD AN OPENAI COMPATIBLE PROVIDER (owner decision 2026-12-08). Safe to run more than once. Depends on 002, 021.
-- Script 021 created this procedure with ActionId 1 RESERVED (a provider was not added by staff). This script re-creates it (CREATE OR ALTER) with every other action of 021 unchanged:
--
-- @ActionId, in ascending order with no gaps: 1 = ADD A PROVIDER (DefaultNumber.One, was reserved): kind 4 ONLY (an OpenAI compatible API: the service already has the adapter), a name, a code of the characters
--   a-z, 0-9 and - (at most 50), and an https BaseUrl that includes the version path (for example https://api.x.ai/v1). Id -1 = a provider with this code already exists (checked under UPDLOCK, HOLDLOCK
--   inside the transaction; the unique index UX_Provider_Code is the backstop), Id -2 = the kind is not 4, the code is not a slug, the name is blank or the BaseUrl is not an https address; returns the new Id.
--   The new provider is Active with HasAdapter 1. A ConfigAuditLog row is written and ConfigVersion bumped in the same transaction. The API has already screened the URL with OutboundUrlPolicy
--   (no credentials, no query, no private or loopback address); this procedure keeps only the shape guard, so a direct call cannot store a non-https address.
--   2 = update a provider (Two): display name, base URL (NULL = the provider's public endpoint) and the active flag; returns RowsAffected (0 = no such provider),
--   3 = RESERVED (Three; providers are deactivated, never deleted: the action ends in THROW),
--   4 = get one provider (Four), 5 = the provider catalogue (Five): every provider with its number of models and of active models; bounded and tiny, so it returns the whole list and is not paged.
-- Indexes used: PK_Provider, UX_Provider_Code, IX_Model_ProviderId.
CREATE OR ALTER PROCEDURE AIAssistant.usp_Provider_Manage
    @ActionId  int,
    @Id        int           = NULL,
    @Name      nvarchar(100) = NULL,
    @BaseUrl   nvarchar(500) = NULL,
    @IsActive  bit           = NULL,
    @UpdatedBy int           = NULL,
    @Code      nvarchar(50)  = NULL,
    @Kind      tinyint       = NULL,
    @CreatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a provider (kind 4 only)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int, @AddAfter nvarchar(max);

            IF @Kind IS NULL OR @Kind <> 4
               OR @Code IS NULL OR LEN(@Code) = 0 OR (@Code COLLATE Latin1_General_BIN) LIKE N'%[^a-z0-9-]%'
               OR @Name IS NULL OR LEN(LTRIM(RTRIM(@Name))) = 0
               OR @BaseUrl IS NULL OR @BaseUrl NOT LIKE N'https://_%'
                SET @NewId = -2;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.Provider WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code)
                SET @NewId = -1;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.Provider (Code, Name, Kind, BaseUrl, HasAdapter, IsActive, CreatedBy)
                VALUES (@Code, LTRIM(RTRIM(@Name)), @Kind, @BaseUrl, 1, 1, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                SELECT @AddAfter = (SELECT p.Id, p.Code, p.Name, p.Kind, p.BaseUrl, p.HasAdapter, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Provider', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @AddAfter, @CreatedBy);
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
    ELSE IF @ActionId = 2   -- update a provider
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Before nvarchar(max), @After nvarchar(max), @Rows int;
            SELECT @Before = (SELECT p.Id, p.Name, p.BaseUrl, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.Provider SET Name = @Name, BaseUrl = @BaseUrl, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            SET @Rows = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                SELECT @After = (SELECT p.Id, p.Name, p.BaseUrl, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Provider', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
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
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A provider is deactivated and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- get one provider
        SELECT p.Id, p.Code, p.Name, p.Kind, p.BaseUrl, p.HasAdapter, p.IsActive FROM AIAssistant.Provider AS p WHERE p.Id = @Id;
    ELSE IF @ActionId = 5   -- the provider catalogue (the whole list)
        SELECT p.Id, p.Code, p.Name, p.Kind, p.BaseUrl, p.HasAdapter, p.IsActive,
               (SELECT COUNT(1) FROM AIAssistant.Model AS m WHERE m.ProviderId = p.Id) AS ModelCount,
               (SELECT COUNT(1) FROM AIAssistant.Model AS m WHERE m.ProviderId = p.Id AND m.IsActive = 1) AS ActiveModelCount,
               p.UpdatedAt
        FROM AIAssistant.Provider AS p
        ORDER BY p.Kind, p.Id;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_Model_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_Model_Manage: the models of the AI Providers & Models page of the Acutis portal (menu feature 28). Safe to run more than once. Depends on 002, 021.
-- A model is never deleted: staff set IsActive = 0. The model code is fixed once saved (the usage history and the provider call use it); to change it, add a new model.
-- ToolChatStatus is the result of the tool-chat evaluation and is not edited here. A CHECK constraint keeps the limits of a model positive and the output below the context window.
--
-- @ActionId, in ascending order with no gaps: 1 = add a model (DefaultNumber.One): the provider must exist (Id -1) and the code must be new for that provider (Id -2, checked under
--   UPDLOCK, HOLDLOCK inside the transaction); returns the new Id; writes a ConfigAuditLog row and bumps ConfigVersion, 2 = update a model (Two): display name, capability flags,
--   context window, maximum output and the active flag; returns RowsAffected (0 = no such model), 3 = RESERVED (Three; a model is deactivated, never deleted: the action ends in THROW),
--   4 = RESERVED (Four; the list already carries every column of a model: the action ends in THROW), 5 = list the models (Five): the models of @ProviderId (every provider when NULL),
--   active ones first then by display name, with HasPrice = 1 when a price is in force today; a provider has a handful of models, so it returns the whole list and is not paged.
-- Indexes used: IX_Model_ProviderId (script 021), UX_Model_Provider_ModelCode, UX_ModelPrice_Model_EffectiveFrom (script 002: the HasPrice check).

-- AIAssistant service, step 41: THE SIZE OF A MODEL (owner decision 2026-12-08: on the key place staff can add a small, a medium and a large model, n models). Safe to run more than once. Depends on 002, 022.
--   * AIAssistant.Model.SizeTier tinyint NULL: 1 Small, 2 Medium, 3 Large, NULL = not classified. CHECK CK_Model_SizeTier keeps it to 1 to 3.
--   * The three Claude models of script 002 get Haiku 1, Sonnet 2, Opus 3, only where SizeTier is still NULL (a size staff already set is never overwritten).
--   * usp_Model_Manage is re-created (CREATE OR ALTER) with every action of 022 unchanged except as noted: ActionId 1 (add) and 2 (update) take @SizeTier, ActionId 5 (list) returns it, and the audit JSON holds it.
--
-- AIAssistant.usp_Model_Manage. @ActionId, in ascending order with no gaps: 1 = add a model (DefaultNumber.One): the provider must exist (Id -1) and the code must be new for that provider (Id -2, checked under
--   UPDLOCK, HOLDLOCK inside the transaction); returns the new Id, 2 = update a model (Two): display name, capability flags, context window, maximum output, SIZE TIER and the active flag; returns RowsAffected
--   (0 = no such model), 3 = RESERVED (Three; a model is deactivated, never deleted: the action ends in THROW), 4 = RESERVED (Four; the list already carries every column of a model: the action ends in THROW),
--   5 = list the models (Five): the models of @ProviderId (every provider when NULL), active ones first then by display name, with HasPrice = 1 when a price is in force today and the SizeTier; a provider
--   has a handful of models, so it returns the whole list and is not paged,
--   6 = NEW (Six): the ACTIVE models staff can pick for a customer (the picker of the AI Customers form, which needs it BEFORE the account exists): Id, DisplayName, ModelCode, SizeTier, ProviderId, ordered by
--   size (unclassified last), then display name, then Id. @ProviderId given = the active models of that provider; else @AccountId given = the active models of every provider the account has a key for (its
--   active or invalid client key and its platform key); else every active model. Bounded (a handful of models per provider), so it is not paged.
-- Indexes used: IX_Model_ProviderId (script 021), UX_Model_Provider_ModelCode, UX_ModelPrice_Model_EffectiveFrom (script 002: the HasPrice check), IX_ApiCredential_AccountId (script 004).

-- AIAssistant.usp_Chat_Manage ActionId 8 and AIAssistant.usp_Model_Manage ActionId 6, step 52: THE MODELS ACROSS ALL THE KEYS OF A CUSTOMER (owner decision 2026-12-08, see scripts 047 and 048). Safe to run more than once. Depends on 022, 041, 045, 048.
-- Scripts 045 and 041 created the current text of these procedures; this script re-creates both (CREATE OR ALTER) with every other action unchanged, so no applied script is edited.
--
-- AIAssistant.usp_Chat_Manage. @ActionId, in ascending order with no gaps: 1 = start a conversation (DefaultNumber.One), 2 = add a message (Two: NULL when the conversation is not the user's), 3 = RESERVED (Three), 4 = the last @PageSize
--   messages of a conversation, oldest first (Four), 5 = the user's conversations: one page, then the total count (Five), 6 = the MODEL CALLS of TODAY (UTC) of one user and one account (Six), 7 = the FAQ answers of TODAY of one user (Seven),
--   8 = CHANGED (Eight): the MODELS the signed-in user can pick for an account: Id, DisplayName, SizeTier, IsDefault and the NEW ProviderName, at most 20 rows, smallest size first (unclassified last), then provider name, then display name,
--       from AIAssistant.fn_AccountModel_AllowedAll(@AccountId) = the allowed models across ALL the usable keys of the account (script 048: one list, a Gemini model next to a Grok model; the default is flagged once). @AccountId is the value
--       usp_Access_Resolve answered (the service never takes it from the request). @CredentialId is still accepted and IGNORED (the key of each model is resolved by the access procedure when the model is used).
-- AIAssistant.usp_Model_Manage. @ActionId, in ascending order with no gaps (all of script 041 unchanged except ActionId 6): 1 = add a model, 2 = update a model, 3 and 4 = RESERVED, 5 = list the models of a provider (the whole list),
--   6 = CHANGED (Six): the ACTIVE models staff can pick for a customer (the picker of the AI Customers form, which needs it BEFORE the account exists): Id, DisplayName, ModelCode, SizeTier, ProviderId, ordered by size (unclassified last), display
--       name, Id. NEW parameter @ProviderIds (a comma separated list of provider ids, at most the ids given; NULL or empty = as before). The first rule that applies wins: @ProviderId given = the active models of that provider; else @ProviderIds
--       given = the active models of those providers; else @AccountId given = the active models of the providers of the account's USABLE keys (own keys and linked platform keys, fn_AccountKey_Usable); else every active model. Bounded, not paged.
-- Indexes used: IX_ApiCredential_AccountId, PK_TenantAiAccountKey, PK_ApiCredential, IX_Model_ProviderId, PK_TenantAiAccountModel, PK_ApiCredentialModel, IX_Conversation_User, IX_ConversationMessage_Conversation, IX_AssistantRequest_User_CreatedAt, IX_AssistantRequest_Account_CreatedAt.

-- AIAssistant, step 56: NO MODEL PRICES (owner decision 2026-12-09: "I don't want the model pricing"). Safe to run more than once. Depends on 006, 022, 024, 036, 041, 052.
-- Scripts 036 and 052 created the current text of AIAssistant.usp_Usage_Manage and AIAssistant.usp_Model_Manage; this script re-creates both (CREATE OR ALTER) so no applied script is edited.
-- NOTHING in the chat, the usage or the access path needs a price row any more. The table AIAssistant.ModelPrice, its procedure AIAssistant.usp_ModelPrice_Manage (script 023) and the column AssistantRequest.Cost STAY in the database
-- untouched (old rows, no data loss); the API no longer calls usp_ModelPrice_Manage and no code reads a price. TOKEN WEIGHTS (script 024, usp_TokenWeight_Manage) stay: they decide how many limit tokens one real token costs and
-- do not need a price.
-- usp_Usage_Manage @ActionId, in ascending order with no gaps: 1 = record one model call (One: CHANGED: the weighted tokens come from AIAssistant.TokenWeight as before; NO price is read and AssistantRequest.Cost is stored NULL; the key's
--   token limit is debited through usp_TokenBudget_Manage ActionId 6 in the same transaction; the first result row is RequestId and WeightedTokens (the Cost column is gone), the second the debited budgets), 2 = RESERVED (Two), 3 = RESERVED
--   (Three), 4 = get one request (Four: the Cost column is gone), 5 = usage list (Five: CHANGED: the Cost column is gone; everything else, Source and SavedTokens included, unchanged), 6 = usage summary per account and its totals (Six:
--   CHANGED: Cost and UnpricedRequests are gone from the account rows and from the totals row; Requests, WeightedTokens, InputTokens, OutputTokens, FaqAnswerCount, SavedTokens, CacheReadTokens, CacheWriteTokens and CacheHitRatio are
--   unchanged; a sort by Cost is no longer a sort column and falls back to the default order, weighted tokens highest first).
-- usp_Model_Manage @ActionId (script 052 unchanged except 5): 1 add a model, 2 update a model, 3 and 4 RESERVED, 5 = list the models of @ProviderId, every provider when NULL (CHANGED: the HasPrice column is gone; no price table is read),
--   6 = the picker of active models (unchanged).
-- Indexes used: IX_AssistantRequest_Account, IX_AssistantRequest_UserId, IX_AssistantRequest_CreatedAt, IX_Model_ProviderId, UX_Model_Provider_ModelCode.
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Model_Manage
    @ActionId          int,
    @Id                int           = NULL,
    @ProviderId        int           = NULL,
    @ModelCode         nvarchar(100) = NULL,
    @DisplayName       nvarchar(100) = NULL,
    @SupportsTools     bit           = NULL,
    @SupportsStreaming bit           = NULL,
    @SupportsCaching   bit           = NULL,
    @SupportsThinking  bit           = NULL,
    @ContextWindow     int           = NULL,
    @MaxOutputTokens   int           = NULL,
    @IsActive          bit           = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @SizeTier          tinyint       = NULL,
    @AccountId         int           = NULL,
    @ProviderIds       nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- add a model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @NewId int, @After nvarchar(max);

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.Provider WHERE Id = @ProviderId)
                SET @NewId = -1;
            ELSE IF EXISTS (SELECT 1 FROM AIAssistant.Model WITH (UPDLOCK, HOLDLOCK) WHERE ProviderId = @ProviderId AND ModelCode = @ModelCode)
                SET @NewId = -2;
            ELSE
            BEGIN
                INSERT INTO AIAssistant.Model (ProviderId, ModelCode, DisplayName, SupportsTools, SupportsStreaming, SupportsCaching, SupportsThinking, ContextWindow, MaxOutputTokens, SizeTier, IsActive, CreatedBy)
                VALUES (@ProviderId, @ModelCode, @DisplayName, ISNULL(@SupportsTools, 0), ISNULL(@SupportsStreaming, 0), ISNULL(@SupportsCaching, 0), ISNULL(@SupportsThinking, 0),
                        @ContextWindow, @MaxOutputTokens, @SizeTier, ISNULL(@IsActive, 1), @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.SizeTier, m.IsActive
                                 FROM AIAssistant.Model AS m WHERE m.Id = @NewId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Model', CAST(@NewId AS nvarchar(50)), N'Insert', NULL, @After, @CreatedBy);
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
    ELSE IF @ActionId = 2   -- update a model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Before nvarchar(max), @Rows int;
            SELECT @Before = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.SizeTier, m.IsActive
                              FROM AIAssistant.Model AS m WHERE m.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

            UPDATE AIAssistant.Model
            SET DisplayName = @DisplayName, SupportsTools = ISNULL(@SupportsTools, SupportsTools), SupportsStreaming = ISNULL(@SupportsStreaming, SupportsStreaming),
                SupportsCaching = ISNULL(@SupportsCaching, SupportsCaching), SupportsThinking = ISNULL(@SupportsThinking, SupportsThinking),
                ContextWindow = @ContextWindow, MaxOutputTokens = @MaxOutputTokens, SizeTier = @SizeTier, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;
            SET @Rows = @@ROWCOUNT;

            IF @Rows > 0
            BEGIN
                SELECT @After = (SELECT m.Id, m.ProviderId, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow, m.MaxOutputTokens, m.SizeTier, m.IsActive
                                 FROM AIAssistant.Model AS m WHERE m.Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'Model', CAST(@Id AS nvarchar(50)), N'Update', @Before, @After, @UpdatedBy);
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
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A model is deactivated and never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- reserved
        THROW 50003, 'The model list carries every column of a model; ActionId 4 is reserved.', 1;
    ELSE IF @ActionId = 5   -- list the models of a provider (the whole list)
    BEGIN
        SELECT m.Id, m.ProviderId, p.Name AS ProviderName, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow,
               m.MaxOutputTokens, m.ToolChatStatus, m.IsActive,
               m.UpdatedAt, m.SizeTier
        FROM AIAssistant.Model AS m
        INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId
        WHERE @ProviderId IS NULL OR m.ProviderId = @ProviderId
        ORDER BY m.IsActive DESC, m.DisplayName, m.Id;
    END
    ELSE IF @ActionId = 6   -- the active models staff can pick (a provider, several providers, the providers of an account, or all)
    BEGIN
        DECLARE @PickProviders TABLE (ProviderId int NOT NULL PRIMARY KEY);
        IF LTRIM(RTRIM(@ProviderIds)) = N'' SET @ProviderIds = NULL;
        IF @ProviderId IS NULL AND @ProviderIds IS NOT NULL
            INSERT INTO @PickProviders (ProviderId)
            SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) FROM STRING_SPLIT(@ProviderIds, N',') AS s WHERE TRY_CAST(LTRIM(RTRIM(s.value)) AS int) IS NOT NULL;
        IF @ProviderId IS NULL AND NOT EXISTS (SELECT 1 FROM @PickProviders) AND @AccountId IS NOT NULL
            INSERT INTO @PickProviders (ProviderId) SELECT DISTINCT u.ProviderId FROM AIAssistant.fn_AccountKey_Usable(@AccountId) AS u;

        SELECT m.Id, m.DisplayName, m.ModelCode, m.SizeTier, m.ProviderId
        FROM AIAssistant.Model AS m
        WHERE m.IsActive = 1
          AND (@ProviderId IS NOT NULL AND m.ProviderId = @ProviderId
               OR @ProviderId IS NULL AND EXISTS (SELECT 1 FROM @PickProviders AS pp WHERE pp.ProviderId = m.ProviderId)
               OR @ProviderId IS NULL AND @AccountId IS NULL AND @ProviderIds IS NULL)
        ORDER BY ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- ======================================================================================================================================================
-- usp_TokenWeight_Manage
-- ======================================================================================================================================================

-- AIAssistant.usp_TokenWeight_Manage: the token weights of the AI Providers & Models page (menu feature 28). Safe to run more than once. Depends on 002, 022.
-- A weight says how many budget tokens one real token costs (input 1, output 1, cache write 1, cache read 0.1 by default). The default row (ModelId NULL) is seeded by script 002 and
-- applies to every model without a row of its own; a model row overrides it. usp_Usage_Manage ActionId 1 reads the weights; the caller never supplies them.
-- A CHECK constraint keeps every weight between 0 and 10 (the API validator says the same).
--
-- @ActionId, in ascending order with no gaps: 1 = save the weights of one scope (DefaultNumber.One): @ModelId NULL changes the default row (added when it is missing), a model id changes
--   that model's override (added when the model has none); an unknown model returns Id -1; returns the row Id; writes a before/after ConfigAuditLog row and bumps ConfigVersion,
--   2 = RESERVED (Two; the save above adds and changes), 3 = RESERVED (Three; a weight row is never deleted), 4 = RESERVED (Four; the list carries every column), 5 = the weights (Five): the
--   default row first, then the models with an override by provider and display name; bounded (one row per model at most), so it returns the whole list.
-- Indexes used: UX_TokenWeight_ModelId (the filtered unique index of script 002).
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_TokenWeight_Manage
    @ActionId         int,
    @ModelId          int           = NULL,
    @InputWeight      decimal(9, 4) = NULL,
    @OutputWeight     decimal(9, 4) = NULL,
    @CacheWriteWeight decimal(9, 4) = NULL,
    @CacheReadWeight  decimal(9, 4) = NULL,
    @UpdatedBy        int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- save the weights of the default row or of one model
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @RowId int, @Before nvarchar(max), @After nvarchar(max), @Action nvarchar(20);

            IF @ModelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM AIAssistant.Model WHERE Id = @ModelId)
                SET @RowId = -1;
            ELSE
            BEGIN
                SELECT @RowId = w.Id FROM AIAssistant.TokenWeight AS w WITH (UPDLOCK, HOLDLOCK) WHERE (@ModelId IS NULL AND w.ModelId IS NULL) OR w.ModelId = @ModelId;

                IF @RowId IS NULL
                BEGIN
                    INSERT INTO AIAssistant.TokenWeight (ModelId, InputWeight, OutputWeight, CacheWriteWeight, CacheReadWeight, UpdatedBy)
                    VALUES (@ModelId, @InputWeight, @OutputWeight, @CacheWriteWeight, @CacheReadWeight, @UpdatedBy);
                    SET @RowId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Action = N'Insert';
                END
                ELSE
                BEGIN
                    SELECT @Before = (SELECT w.Id, w.ModelId, w.InputWeight, w.OutputWeight, w.CacheWriteWeight, w.CacheReadWeight FROM AIAssistant.TokenWeight AS w WHERE w.Id = @RowId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                    UPDATE AIAssistant.TokenWeight
                    SET InputWeight = @InputWeight, OutputWeight = @OutputWeight, CacheWriteWeight = @CacheWriteWeight, CacheReadWeight = @CacheReadWeight, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                    WHERE Id = @RowId;
                    SET @Action = N'Update';
                END;

                SELECT @After = (SELECT w.Id, w.ModelId, w.InputWeight, w.OutputWeight, w.CacheWriteWeight, w.CacheReadWeight FROM AIAssistant.TokenWeight AS w WHERE w.Id = @RowId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
                VALUES (N'TokenWeight', CAST(@RowId AS nvarchar(50)), @Action, @Before, @After, @UpdatedBy);
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            END;
            COMMIT TRANSACTION;
            SELECT @RowId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- reserved
        THROW 50003, 'The save of ActionId 1 adds and changes a weight row; ActionId 2 is reserved.', 1;
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'A weight row is never deleted; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- reserved
        THROW 50003, 'The weight list carries every column of a weight row; ActionId 4 is reserved.', 1;
    ELSE IF @ActionId = 5   -- the weights (the whole list)
        SELECT w.Id, w.ModelId, m.ModelCode, m.DisplayName AS ModelName, p.Name AS ProviderName, w.InputWeight, w.OutputWeight, w.CacheWriteWeight, w.CacheReadWeight, w.UpdatedAt
        FROM AIAssistant.TokenWeight AS w
        LEFT JOIN AIAssistant.Model AS m ON m.Id = w.ModelId
        LEFT JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId
        ORDER BY CASE WHEN w.ModelId IS NULL THEN 0 ELSE 1 END, p.Name, m.DisplayName, w.Id;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

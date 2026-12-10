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
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Chat_Manage
    @ActionId       int,
    @ConversationId bigint        = NULL,
    @AccountId      int           = NULL,
    @UserId         int           = NULL,
    @Language       nvarchar(10)  = NULL,
    @Title          nvarchar(200) = NULL,
    @Role           tinyint       = NULL,
    @Content        nvarchar(max) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @CredentialId   int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- start a conversation
    BEGIN
        INSERT INTO AIAssistant.Conversation (AccountId, UserId, Language, Title) VALUES (@AccountId, @UserId, @Language, @Title);
        SELECT CAST(SCOPE_IDENTITY() AS bigint) AS Id;
    END
    ELSE IF @ActionId = 2   -- add a message to the user's own conversation
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @MessageId bigint;
            IF EXISTS (SELECT 1 FROM AIAssistant.Conversation WHERE Id = @ConversationId AND UserId = @UserId)
            BEGIN
                INSERT INTO AIAssistant.ConversationMessage (ConversationId, Role, Content) VALUES (@ConversationId, @Role, @Content);
                SET @MessageId = CAST(SCOPE_IDENTITY() AS bigint);
                UPDATE AIAssistant.Conversation SET LastMessageAt = SYSUTCDATETIME() WHERE Id = @ConversationId;
            END;
            COMMIT TRANSACTION;
            SELECT @MessageId AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved
        THROW 50003, 'Chat text is removed only by the retention job; ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- last messages of the user's own conversation, oldest first
        SELECT m.Id, m.Role, m.Content, m.CreatedAt
        FROM (SELECT TOP (@PageSize) x.Id, x.Role, x.Content, x.CreatedAt
              FROM AIAssistant.ConversationMessage AS x
              INNER JOIN AIAssistant.Conversation AS c ON c.Id = x.ConversationId AND c.UserId = @UserId
              WHERE x.ConversationId = @ConversationId ORDER BY x.Id DESC) AS m
        ORDER BY m.Id;
    ELSE IF @ActionId = 5   -- the user's conversations: one page, then the total count
    BEGIN
        SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt
        FROM AIAssistant.Conversation AS c
        WHERE c.UserId = @UserId AND (@AccountId IS NULL OR c.AccountId = @AccountId)
        ORDER BY c.LastMessageAt DESC, c.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.Conversation WHERE UserId = @UserId AND (@AccountId IS NULL OR AccountId = @AccountId);
    END
    ELSE IF @ActionId = 6   -- the model calls made today (UTC) by the user and by the account, for the per-day limits
    BEGIN
        DECLARE @DayStart datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
        SELECT (SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE UserId = @UserId AND CreatedAt >= @DayStart AND Source = 1) AS UserCalls,
               (SELECT COUNT(1) FROM AIAssistant.AssistantRequest WHERE AccountId = @AccountId AND CreatedAt >= @DayStart AND Source = 1) AS AccountCalls;
    END
    ELSE IF @ActionId = 7   -- the answers from the FAQ that the user received today (UTC), for the per-day FAQ limit
    BEGIN
        DECLARE @FaqDayStart datetime2 = CAST(CAST(SYSUTCDATETIME() AS date) AS datetime2);
        SELECT COUNT(1) AS UserFaqAnswers FROM AIAssistant.AssistantRequest WHERE UserId = @UserId AND CreatedAt >= @FaqDayStart AND Source = 2;
    END
    ELSE IF @ActionId = 8   -- the models the signed-in user can pick for the account of the resolved key
    BEGIN
        -- @AccountId comes from usp_Access_Resolve (never from the request); @CredentialId is accepted and ignored (script 052). The models of ALL the usable keys of the account, at most 20 rows;
        -- the default model is always among them; shown smallest first, then by provider.
        SELECT x.ModelId AS Id, x.DisplayName, x.SizeTier, x.IsDefault, x.ProviderName
        FROM (SELECT TOP (20) a.ModelId, a.DisplayName, a.SizeTier, a.IsDefault, a.ProviderName
              FROM AIAssistant.fn_AccountModel_AllowedAll(@AccountId) AS a
              ORDER BY a.IsDefault DESC, ISNULL(a.SizeTier, 255), a.ProviderName, a.DisplayName, a.ModelId) AS x
        ORDER BY ISNULL(x.SizeTier, 255), x.ProviderName, x.DisplayName, x.ModelId;
    END    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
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
        DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
        SELECT m.Id, m.ProviderId, p.Name AS ProviderName, m.ModelCode, m.DisplayName, m.SupportsTools, m.SupportsStreaming, m.SupportsCaching, m.SupportsThinking, m.ContextWindow,
               m.MaxOutputTokens, m.ToolChatStatus, m.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.ModelPrice AS mp WHERE mp.ModelId = m.Id AND mp.EffectiveFrom <= @Today) THEN 1 ELSE 0 END AS bit) AS HasPrice,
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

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
IF COL_LENGTH(N'AIAssistant.Model', N'SizeTier') IS NULL
    ALTER TABLE AIAssistant.Model ADD SizeTier tinyint NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Model_SizeTier' AND parent_object_id = OBJECT_ID(N'AIAssistant.Model'))
    ALTER TABLE AIAssistant.Model WITH CHECK ADD CONSTRAINT CK_Model_SizeTier CHECK (SizeTier IS NULL OR SizeTier IN (1, 2, 3));
GO

UPDATE m SET SizeTier = v.SizeTier
FROM AIAssistant.Model AS m
INNER JOIN AIAssistant.Provider AS p ON p.Id = m.ProviderId AND p.Code = N'anthropic'
INNER JOIN (VALUES (N'claude-haiku-5-5', CAST(1 AS tinyint)), (N'claude-sonnet-5-5', CAST(2 AS tinyint)), (N'claude-opus-5-5', CAST(3 AS tinyint))) AS v (ModelCode, SizeTier) ON v.ModelCode = m.ModelCode
WHERE m.SizeTier IS NULL;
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
    @AccountId         int           = NULL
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
    ELSE IF @ActionId = 6   -- the active models staff can pick (a provider, the providers of an account, or all)
    BEGIN
        SELECT m.Id, m.DisplayName, m.ModelCode, m.SizeTier, m.ProviderId
        FROM AIAssistant.Model AS m
        WHERE m.IsActive = 1
          AND (@ProviderId IS NOT NULL AND m.ProviderId = @ProviderId
               OR @ProviderId IS NULL AND @AccountId IS NULL
               OR @ProviderId IS NULL AND @AccountId IS NOT NULL
                  AND (m.ProviderId IN (SELECT k.ProviderId FROM AIAssistant.ApiCredential AS k WHERE k.AccountId = @AccountId AND k.Source = 2 AND k.Status IN (1, 2))
                       OR m.ProviderId IN (SELECT k.ProviderId FROM AIAssistant.ApiCredential AS k INNER JOIN AIAssistant.TenantAiAccount AS a ON a.Id = @AccountId AND a.PlatformCredentialId = k.Id)))
        ORDER BY ISNULL(m.SizeTier, 255), m.DisplayName, m.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
